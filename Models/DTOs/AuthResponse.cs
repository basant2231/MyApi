namespace MyApi.Models.DTOs;

/// <summary>
/// What the server sends back after login/register.
/// Now includes refresh token for token rotation.
/// </summary>
public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserType { get; set; } = "participant";
    public DateTime AccessTokenExpiresAt { get; set; }
    public DateTime RefreshTokenExpiresAt { get; set; }
    public bool MfaRequired { get; set; }
    public long? MfaChallengeId { get; set; }
    public string? MfaChallengeToken { get; set; }
    public string? MfaMethodType { get; set; }
}
