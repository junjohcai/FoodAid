using FoodAid.Models;

namespace FoodAid.Services;

public interface IAuthService
{
    event Action? OnAuthStateChanged;

    UserProfile? CurrentUser { get; }
    bool IsAuthenticated { get; }
    bool IsSupabaseConfigured { get; }

    Task<AuthResult> LoginAsync(string email, string password);
    Task<AuthResult> RegisterAsync(RegisterRequest request);
    Task<AuthResult> LoginDemoAsync();
    Task LogoutAsync();
}
