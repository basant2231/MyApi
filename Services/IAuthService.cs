using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string ipAddress);
    Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string ipAddress);
    Task RevokeTokenAsync(string refreshToken, long callerUserId, string ipAddress);
    Task<UserProfile> GetProfileAsync(long userId);
    Task ChangePasswordAsync(long userId, ChangePasswordRequest request);
}
