using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using MyApi.Controllers;
using MyApi.Models.DTOs;
using MyApi.Services;
using MyApi.Validators;
using Xunit;

namespace MyApi.Tests;

public class CoreTests
{
    private static IConfiguration BuildEncryptionConfig(string activeKeyId, Dictionary<string, string> keys, string blindIndexKey)
    {
        var dict = new Dictionary<string, string?>
        {
            ["Encryption:ActiveKeyId"] = activeKeyId,
            ["Encryption:BlindIndexKey"] = blindIndexKey
        };
        foreach (var (k, v) in keys)
            dict[$"Encryption:Keys:{k}"] = v;
        return new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
    }

    [Fact]
    public void AesGcm_RoundTrip_RandomNonces_And_KeyRotation_Work()
    {
        var k1 = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var k2 = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var bi = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        var v1 = new AesGcmEncryptionService(BuildEncryptionConfig("v1", new() { ["v1"] = k1 }, bi));
        var c1 = v1.Encrypt("NRP-2026-123456");
        var c2 = v1.Encrypt("NRP-2026-123456");

        Assert.NotEqual(c1, c2); // Random 12-byte nonce per encryption
        Assert.Equal("NRP-2026-123456", v1.Decrypt(c1));

        // Rotate active key to v2 while retaining v1 for seamless decrypt
        var v2 = new AesGcmEncryptionService(BuildEncryptionConfig("v2", new() { ["v1"] = k1, ["v2"] = k2 }, bi));
        Assert.Equal("NRP-2026-123456", v2.Decrypt(c1));
        var c3 = v2.Encrypt("NRP-2026-654321");
        Assert.Equal("NRP-2026-654321", v2.Decrypt(c3));

        // Tampering must fail GCM authentication tag
        c3[^1] ^= 0xFF;
        Assert.ThrowsAny<CryptographicException>(() => v2.Decrypt(c3));

        // Blind index normalizes whitespace and casing consistently
        Assert.Equal(v1.ComputeBlindIndex(" nrp-2026-123456 "), v2.ComputeBlindIndex("NRP-2026-123456"));
        Assert.Equal(64, v1.ComputeBlindIndex("NRP-2026-123456").Length);
    }

    [Fact]
    public void TotpHelper_ValidatesCurrentCode_And_RejectsBadInput()
    {
        var secret = TotpHelper.GenerateBase32Secret();
        var now = DateTimeOffset.UtcNow;
        var code = TotpHelper.ComputeCurrentCode(secret, now);
        var uri = TotpHelper.BuildOtpAuthUri("NRP Egypt", "reader@example.com", secret);

        Assert.Equal(6, code.Length);
        Assert.StartsWith("otpauth://totp/", uri);
        Assert.True(TotpHelper.VerifyCode(secret, code, now));
        Assert.False(TotpHelper.VerifyCode(secret, "abcdef", now));
        Assert.False(TotpHelper.VerifyCode(secret, code == "000000" ? "111111" : "000000", now));
    }

    [Fact]
    public void FilesController_MagicByteDetection_AllowsRealTypes_And_RejectsSpoofedFiles()
    {
        Assert.Equal("image/jpeg", FilesController.DetectMimeFromMagicBytes(".jpg", [0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("image/png", FilesController.DetectMimeFromMagicBytes(".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.Equal("application/pdf", FilesController.DetectMimeFromMagicBytes(".pdf", "%PDF-1.7"u8));
        Assert.Equal("image/webp", FilesController.DetectMimeFromMagicBytes(".webp", "RIFF\0\0\0\0WEBP"u8));

        // Spoofed executable disguised as .jpg or .pdf must fail
        Assert.Null(FilesController.DetectMimeFromMagicBytes(".jpg", "MZ\x90\x00"u8));
        Assert.Null(FilesController.DetectMimeFromMagicBytes(".pdf", "<html>evil</html>"u8));
        Assert.Null(FilesController.DetectMimeFromMagicBytes(".exe", [0xFF, 0xD8, 0xFF]));
    }

    [Fact]
    public async Task LocalAiProvider_ReturnsFourRubricDimensions_And_HonestProviderLabel()
    {
        var provider = new StructuredLocalAiProvider();
        var questions = provider.GenerateQuestions("Al-Ayyam", "trainer");
        Assert.Equal(4, questions.Count);

        var answers = questions.Select(q => (q.Dimension, new string('x', 5) + " word " + string.Join(' ', Enumerable.Repeat("insight", 30)))).ToList();
        var result = await provider.EvaluateAsync("Al-Ayyam", answers);

        Assert.Equal("local_rubric", result.Provider);
        Assert.Equal(4, result.Scores.Count);
        Assert.True(result.OverallScore > 0);
        Assert.NotEmpty(result.Recommendations);
    }

    [Fact]
    public void SecurityAndComplaintValidators_EnforceRules()
    {
        var regValidator = new RegisterRequestValidator();
        Assert.False(regValidator.Validate(new RegisterRequest { Username = "ab", Email = "bad", Password = "Password123!" }).IsValid);
        Assert.False(regValidator.Validate(new RegisterRequest { Username = "reader_ok", Email = "a@b.com", Password = "Password123!" }).IsValid);
        Assert.False(regValidator.Validate(new RegisterRequest { Username = "reader_ok", Email = "a@b.com", Password = "Short@1" }).IsValid);
        Assert.True(regValidator.Validate(new RegisterRequest { Username = "reader_ok", Email = "a@b.com", Password = "Strong@Password123" }).IsValid);

        var cmpValidator = new CreateComplaintRequestValidator();
        Assert.False(cmpValidator.Validate(new CreateComplaintRequest
        {
            ComplaintType = "other", Priority = "urgent", Subject = "Long", Description = new string('a', 501)
        }).IsValid);
        Assert.True(cmpValidator.Validate(new CreateComplaintRequest
        {
            ComplaintType = "other", Priority = "urgent", Subject = "Ok", Description = new string('a', 500)
        }).IsValid);

        var settingsValidator = new UpdateUserSettingsRequestValidator();
        Assert.False(settingsValidator.Validate(new UpdateUserSettingsRequest { FontScale = 2.0m }).IsValid);
        Assert.True(settingsValidator.Validate(new UpdateUserSettingsRequest { Language = "en", FontScale = 1.25m }).IsValid);

        var reviewValidator = new ReviewBookSubmissionRequestValidator();
        Assert.False(reviewValidator.Validate(new ReviewBookSubmissionRequest { Decision = "rejected" }).IsValid);
        Assert.True(reviewValidator.Validate(new ReviewBookSubmissionRequest { Decision = "rejected", RejectionReason = "Blurry photo" }).IsValid);
    }

    [Fact]
    public void AuthResponse_And_MfaChallenge_SupportTwoStepFlow()
    {
        var pending = new AuthResponse
        {
            Username = "reader",
            Email = "reader@example.com",
            MfaRequired = true,
            MfaChallengeId = 42,
            MfaChallengeToken = "opaque-token",
            MfaMethodType = "totp"
        };

        Assert.True(pending.MfaRequired);
        Assert.Equal(string.Empty, pending.AccessToken);
        Assert.Equal(string.Empty, pending.RefreshToken);
        Assert.Equal(42, pending.MfaChallengeId);
        Assert.Equal("totp", pending.MfaMethodType);
    }
}
