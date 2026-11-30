using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FoodAid.Models;
using FoodAid.Services.Supabase;
using Microsoft.Extensions.Options;

namespace FoodAid.Services;

public class AuthService : IAuthService
{
    private readonly SupabaseSettings _settings;
    private readonly HttpClient _httpClient;

    // Local fallback account store for when Supabase keys are not yet configured
    private static readonly ConcurrentDictionary<string, (string Password, UserProfile Profile)> _localAccounts = new(
        StringComparer.OrdinalIgnoreCase);

    static AuthService()
    {
        _localAccounts["community@sharegood.org"] = ("demo1234", new UserProfile
        {
            Id = "demo-user-ch",
            Email = "community@sharegood.org",
            Name = "Community Hub",
            Initials = "CH",
            AccountType = "Community Organization",
            Badge = "Verified organization",
            Location = "San Francisco, CA",
            MealsSaved = 12480
        });
    }

    public event Action? OnAuthStateChanged;

    public UserProfile? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;

    public bool IsSupabaseConfigured =>
        !string.IsNullOrWhiteSpace(_settings.Url) &&
        !_settings.Url.Contains("your-project.supabase.co", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(_settings.AnonKey) &&
        !_settings.AnonKey.Contains("your-anon-key", StringComparison.OrdinalIgnoreCase);

    public AuthService(IOptions<SupabaseSettings> settings, IHttpClientFactory httpClientFactory)
    {
        _settings = settings.Value;
        _httpClient = httpClientFactory.CreateClient("Supabase");
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        email = email.Trim();

        if (!IsSupabaseConfigured)
        {
            if (_localAccounts.TryGetValue(email, out var record) && record.Password == password)
            {
                CurrentUser = CloneProfile(record.Profile);
                NotifyChanged();
                return new AuthResult { Success = true, User = CurrentUser };
            }

            return new AuthResult
            {
                Success = false,
                ErrorMessage = "Invalid email or password. Try community@sharegood.org / demo1234 or create a new account."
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

            CurrentUser = BuildProfileFromSupabaseUser(authJson.User, authJson.AccessToken);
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
                CurrentUser = BuildProfileFromSupabaseUser(authJson.User, authJson.AccessToken);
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

    public Task<AuthResult> LoginDemoAsync()
    {
        if (_localAccounts.TryGetValue("community@sharegood.org", out var record))
        {
            CurrentUser = CloneProfile(record.Profile);
            NotifyChanged();
            return Task.FromResult(new AuthResult { Success = true, User = CurrentUser });
        }

        return Task.FromResult(new AuthResult { Success = false, ErrorMessage = "Demo account unavailable." });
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
        NotifyChanged();
    }

    private void NotifyChanged() => OnAuthStateChanged?.Invoke();

    private static UserProfile BuildProfileFromSupabaseUser(SupabaseUser user, string accessToken)
    {
        string name = user.UserMetadata?.Name ?? user.Email?.Split('@')[0] ?? "Member";
        string accountType = user.UserMetadata?.AccountType ?? "Community Member";
        string location = user.UserMetadata?.Location ?? "San Francisco, CA";

        return new UserProfile
        {
            Id = user.Id ?? Guid.NewGuid().ToString("N"),
            Email = user.Email ?? string.Empty,
            Name = name,
            Initials = ComputeInitials(name),
            AccountType = accountType,
            Badge = accountType,
            Location = location,
            AccessToken = accessToken
        };
    }

    private static string ComputeInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "SG";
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
