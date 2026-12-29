using MyApi.Models;

namespace MyApi.Services;

public interface ITokenService
{
    string GenerateAccessToken(User user);
    RefreshToken GenerateRefreshToken(string ipAddress, string? userAgent = null);
    string HashToken(string rawToken);
}
