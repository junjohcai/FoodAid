using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FoodAid.Models;
using FoodAid.Services.Supabase;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Options;

namespace FoodAid.Services;

public class AuthService : IAuthService
{
    private const string SessionStorageKey = "foodaid_auth_user";

    private readonly SupabaseSettings _settings;
    private readonly HttpClient _httpClient;
    private readonly ProtectedLocalStorage _localStorage;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    // Local fallback account store for when Supabase keys are not yet configured
    private static readonly ConcurrentDictionary<string, (string Password, UserProfile Profile)> _localAccounts = new(
        StringComparer.OrdinalIgnoreCase);

    static AuthService()
    {
        _localAccounts["community@foodaid.org"] = ("demo1234", new UserProfile
        {
            Id = "demo-user-ch",
            Email = "community@foodaid.org",
            Name = "Community Hub",
            Initials = "CH",
            AccountType = "Community Organization",
            Badge = "Verified organization",
            Location = "Cebu City, Cebu",
            MealsSaved = 12480
        });
    }

    public event Action? OnAuthStateChanged;

    public UserProfile? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;
    public bool IsInitialized { get; private set; }

    public bool IsSupabaseConfigured =>
        !string.IsNullOrWhiteSpace(_settings.Url) &&
        !_settings.Url.Contains("your-project.supabase.co", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(_settings.AnonKey) &&
        !_settings.AnonKey.Contains("your-anon-key", StringComparison.OrdinalIgnoreCase);

    public AuthService(
        IOptions<SupabaseSettings> settings,
        IHttpClientFactory httpClientFactory,
        ProtectedLocalStorage localStorage)
    {
        _settings = settings.Value;
        _httpClient = httpClientFactory.CreateClient("Supabase");
        _localStorage = localStorage;
    }

    public async Task InitializeAsync()
    {
        if (IsInitialized) return;

        await _initLock.WaitAsync();
        try
        {
            if (IsInitialized) return;

            try
            {
                var stored = await _localStorage.GetAsync<UserProfile>(SessionStorageKey);
                if (stored.Success && stored.Value != null)
                {
                    var profile = stored.Value;

                    if (IsSupabaseConfigured)
                    {
                        if (string.IsNullOrWhiteSpace(profile.AccessToken))
                        {
                            // Stale local-mode session; clear it now that Supabase is configured
                            await ClearSessionStorageAsync();
                        }
                        else if (!string.IsNullOrWhiteSpace(profile.RefreshToken) &&
                                 (profile.TokenExpiresAtUtc == null || profile.TokenExpiresAtUtc <= DateTime.UtcNow.AddMinutes(2)))
                        {
                            var refreshed = await TryRefreshSupabaseTokenAsync(profile);
                            if (refreshed != null)
                            {
                                CurrentUser = refreshed;
                                await SaveSessionStorageAsync(CurrentUser);
                            }
                            else
                            {
                                await ClearSessionStorageAsync();
                            }
                        }
                        else
                        {
                            CurrentUser = profile;
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(profile.AccessToken))
                        {
                            await ClearSessionStorageAsync();
                        }
                        else
                        {
                            CurrentUser = profile;
                        }
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // Prerendering: JS interop is not available yet; retry once circuit is interactive
                return;
            }
            catch
            {
                // Corrupted or expired DataProtection payload; clear storage cleanly
                await ClearSessionStorageAsync();
                CurrentUser = null;
            }

            IsInitialized = true;
            NotifyChanged();
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        email = email.Trim();

        if (!IsSupabaseConfigured)
        {
            if (_localAccounts.TryGetValue(email, out var record) && record.Password == password)
            {
                CurrentUser = CloneProfile(record.Profile);
                IsInitialized = true;
                await SaveSessionStorageAsync(CurrentUser);
                NotifyChanged();
                return new AuthResult { Success = true, User = CurrentUser };
            }

            return new AuthResult
            {
                Success = false,
                ErrorMessage = "Invalid email or password. Try community@foodaid.org / demo1234 or create a new account."
            };
        }

        try
        {
            var baseUrl = _settings.Url.TrimEnd('/');
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/auth/v1/token?grant_type=password");
            req.Headers.Add("apikey", _settings.AnonKey);
            req.Content = JsonContent.Create(new { email, password });

            var resp = await _httpClient.SendAsync(req);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = ParseSupabaseError(body, "Sign in failed. Check your email and password.")
                };
            }

            var authJson = JsonSerializer.Deserialize<SupabaseAuthResponse>(body);
            if (authJson?.User == null || string.IsNullOrEmpty(authJson.AccessToken))
            {
                return new AuthResult { Success = false, ErrorMessage = "Unexpected response from Supabase Auth." };
            }

            CurrentUser = BuildProfileFromSupabaseUser(authJson);
            IsInitialized = true;
            await SaveSessionStorageAsync(CurrentUser);
            NotifyChanged();
            return new AuthResult { Success = true, User = CurrentUser };
        }
        catch (Exception ex)
        {
            return new AuthResult { Success = false, ErrorMessage = $"Connection error: {ex.Message}" };
        }
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var name = request.Name.Trim();

        if (!IsSupabaseConfigured)
        {
            if (_localAccounts.ContainsKey(email))
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "An account with this email already exists."
                };
            }

            var profile = new UserProfile
            {
                Id = Guid.NewGuid().ToString("N"),
                Email = email,
                Name = name,
                Initials = ComputeInitials(name),
                AccountType = request.AccountType,
                Badge = request.AccountType,
                Location = request.Location
            };

            _localAccounts[email] = (request.Password, profile);
            CurrentUser = CloneProfile(profile);
            IsInitialized = true;
            await SaveSessionStorageAsync(CurrentUser);
            NotifyChanged();
            return new AuthResult { Success = true, User = CurrentUser };
        }

        try
        {
            var baseUrl = _settings.Url.TrimEnd('/');
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/auth/v1/signup");
            req.Headers.Add("apikey", _settings.AnonKey);
            req.Content = JsonContent.Create(new
            {
                email,
                password = request.Password,
                data = new
                {
                    name,
                    account_type = request.AccountType,
                    location = request.Location
                }
            });

            var resp = await _httpClient.SendAsync(req);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = ParseSupabaseError(body, "Registration failed. Please try again.")
                };
            }

            var authJson = JsonSerializer.Deserialize<SupabaseAuthResponse>(body);

            // If email confirmation is disabled in Supabase, an access_token is returned immediately
            if (authJson?.User != null && !string.IsNullOrEmpty(authJson.AccessToken))
            {
                CurrentUser = BuildProfileFromSupabaseUser(authJson);
                IsInitialized = true;
                await SaveSessionStorageAsync(CurrentUser);
                NotifyChanged();
                return new AuthResult { Success = true, User = CurrentUser };
            }

            // Email confirmation required
            return new AuthResult
            {
                Success = true,
                InfoMessage = "Account created! Please check your email to confirm your account before signing in."
            };
        }
        catch (Exception ex)
        {
            return new AuthResult { Success = false, ErrorMessage = $"Connection error: {ex.Message}" };
        }
    }

    public async Task<AuthResult> LoginDemoAsync()
    {
        if (_localAccounts.TryGetValue("community@foodaid.org", out var record))
        {
            CurrentUser = CloneProfile(record.Profile);
            IsInitialized = true;
            await SaveSessionStorageAsync(CurrentUser);
            NotifyChanged();
            return new AuthResult { Success = true, User = CurrentUser };
        }

        return new AuthResult { Success = false, ErrorMessage = "Demo account unavailable." };
    }

    public async Task LogoutAsync()
    {
        if (IsSupabaseConfigured && !string.IsNullOrEmpty(CurrentUser?.AccessToken))
        {
            try
            {
                var baseUrl = _settings.Url.TrimEnd('/');
                using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/auth/v1/logout");
                req.Headers.Add("apikey", _settings.AnonKey);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CurrentUser.AccessToken);
                await _httpClient.SendAsync(req);
            }
            catch
            {
                // Ignore network failure during local sign out
            }
        }

        CurrentUser = null;
        await ClearSessionStorageAsync();
        NotifyChanged();
    }

    private async Task SaveSessionStorageAsync(UserProfile profile)
    {
        try
        {
            await _localStorage.SetAsync(SessionStorageKey, profile);
        }
        catch
        {
            // Ignore storage errors during non-interactive phases
        }
    }

    private async Task ClearSessionStorageAsync()
    {
        try
        {
            await _localStorage.DeleteAsync(SessionStorageKey);
        }
        catch
        {
            // Ignore storage errors during non-interactive phases
        }
    }

    private async Task<UserProfile?> TryRefreshSupabaseTokenAsync(UserProfile existing)
    {
        try
        {
            var baseUrl = _settings.Url.TrimEnd('/');
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/auth/v1/token?grant_type=refresh_token");
            req.Headers.Add("apikey", _settings.AnonKey);
            req.Content = JsonContent.Create(new { refresh_token = existing.RefreshToken });

            var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;

            var body = await resp.Content.ReadAsStringAsync();
            var authJson = JsonSerializer.Deserialize<SupabaseAuthResponse>(body);
            if (authJson?.User == null || string.IsNullOrEmpty(authJson.AccessToken))
                return null;

            return BuildProfileFromSupabaseUser(authJson);
        }
        catch
        {
            // Keep existing session if token hasn't actually expired yet
            if (existing.TokenExpiresAtUtc.HasValue && existing.TokenExpiresAtUtc.Value > DateTime.UtcNow)
                return existing;
            return null;
        }
    }

    private void NotifyChanged() => OnAuthStateChanged?.Invoke();

    private static UserProfile BuildProfileFromSupabaseUser(SupabaseAuthResponse authJson)
    {
        var user = authJson.User!;
        string name = user.UserMetadata?.Name ?? user.Email?.Split('@')[0] ?? "Member";
        string accountType = user.UserMetadata?.AccountType ?? "Community Member";
        string location = user.UserMetadata?.Location ?? "Cebu City, Cebu";
        var expiresIn = authJson.ExpiresIn > 0 ? authJson.ExpiresIn : 3600;

        return new UserProfile
        {
            Id = user.Id ?? Guid.NewGuid().ToString("N"),
            Email = user.Email ?? string.Empty,
            Name = name,
            Initials = ComputeInitials(name),
            AccountType = accountType,
            Badge = accountType,
            Location = location,
            AccessToken = authJson.AccessToken,
            RefreshToken = authJson.RefreshToken,
            TokenExpiresAtUtc = DateTime.UtcNow.AddSeconds(expiresIn)
        };
    }

    private static string ComputeInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "FA";
        if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }

    private static UserProfile CloneProfile(UserProfile source) => new()
    {
        Id = source.Id,
        Email = source.Email,
        Name = source.Name,
        Initials = source.Initials,
        AccountType = source.AccountType,
        Badge = source.Badge,
        Location = source.Location,
        AccessToken = source.AccessToken,
        RefreshToken = source.RefreshToken,
        TokenExpiresAtUtc = source.TokenExpiresAtUtc,
        MealsSaved = source.MealsSaved
    };

    private static string ParseSupabaseError(string body, string fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error_description", out var desc) && !string.IsNullOrWhiteSpace(desc.GetString()))
                return desc.GetString()!;
            if (doc.RootElement.TryGetProperty("msg", out var msg) && !string.IsNullOrWhiteSpace(msg.GetString()))
                return msg.GetString()!;
            if (doc.RootElement.TryGetProperty("message", out var message) && !string.IsNullOrWhiteSpace(message.GetString()))
                return message.GetString()!;
        }
        catch
        {
            // Ignore malformed JSON
        }
        return fallback;
    }

    private sealed class SupabaseAuthResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonPropertyName("user")]
        public SupabaseUser? User { get; set; }
    }

    private sealed class SupabaseUser
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("user_metadata")]
        public SupabaseMetadata? UserMetadata { get; set; }
    }

    private sealed class SupabaseMetadata
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("account_type")]
        public string? AccountType { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }
    }
}
