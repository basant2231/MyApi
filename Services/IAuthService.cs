using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string ipAddress, string? userAgent = null);
    Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress, string? userAgent = null);
    Task<AuthResponse> VerifyMfaLoginAsync(MfaLoginVerifyRequest request, string ipAddress, string? userAgent = null);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string ipAddress, string? userAgent = null);
    Task RevokeTokenAsync(string refreshToken, long callerUserId, string ipAddress);
    Task<int> LogoutAllAsync(long userId, string ipAddress);
    Task<List<ActiveSessionResponse>> GetActiveSessionsAsync(long userId);
    Task<UserProfile> GetProfileAsync(long userId);
    Task<UserProfile> AcceptTermsAsync(long userId, string termsVersion, string ipAddress);
    Task ChangePasswordAsync(long userId, ChangePasswordRequest request, string ipAddress);
    Task<MaskedNrpCodeResponse> SetNrpCodeAsync(long userId, string rawCode, string ipAddress);
    Task<MaskedNrpCodeResponse> GetMaskedNrpCodeAsync(long userId, string ipAddress);
}
