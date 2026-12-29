using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace MyApi.Services;

/// <summary>
/// Pure .NET 11 RFC 6238 TOTP helper (HMAC-SHA1, 6 digits, 30s period, ±1 step drift).
/// Compatible with Google Authenticator and Microsoft Authenticator — zero external packages.
/// </summary>
public static class TotpHelper
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string GenerateBase32Secret(int byteLength = 20)
        => ToBase32(RandomNumberGenerator.GetBytes(byteLength));

    public static string BuildOtpAuthUri(string issuer, string accountLabel, string secretBase32)
        => $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountLabel)}" +
           $"?secret={secretBase32}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period=30";

    public static bool VerifyCode(string secretBase32, string code, DateTimeOffset? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 6 || !code.All(char.IsDigit))
            return false;

        var key = FromBase32(secretBase32);
        var counter = (utcNow ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30;
        var expectedBytes = Encoding.ASCII.GetBytes(code);

        for (long delta = -1; delta <= 1; delta++)
        {
            var candidate = ComputeHotp(key, counter + delta);
            if (CryptographicOperations.FixedTimeEquals(expectedBytes, Encoding.ASCII.GetBytes(candidate)))
                return true;
        }
        return false;
    }

    public static string ComputeCurrentCode(string secretBase32, DateTimeOffset? utcNow = null)
    {
        var key = FromBase32(secretBase32);
        var counter = (utcNow ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30;
        return ComputeHotp(key, counter);
    }

    private static string ComputeHotp(byte[] key, long counter)
    {
        Span<byte> counterBytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);
        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(key, counterBytes, hash);
        var offset = hash[19] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
                   | (hash[offset + 1] << 16)
                   | (hash[offset + 2] << 8)
                   | hash[offset + 3];
        var otp = binary % 1_000_000;
        return otp.ToString("D6");
    }

    private static string ToBase32(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                sb.Append(Base32Alphabet[(buffer >> bitsLeft) & 31]);
            }
        }
        if (bitsLeft > 0)
            sb.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 31]);
        return sb.ToString();
    }

    private static byte[] FromBase32(string base32)
    {
        var cleaned = base32.Trim().TrimEnd('=').ToUpperInvariant();
        var output = new List<byte>(cleaned.Length * 5 / 8);
        int buffer = 0, bitsLeft = 0;
        foreach (var c in cleaned)
        {
            var idx = Base32Alphabet.IndexOf(c);
            if (idx < 0) throw new FormatException("Invalid Base32 character.");
            buffer = (buffer << 5) | idx;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                output.Add((byte)((buffer >> bitsLeft) & 0xFF));
            }
        }
        return [.. output];
    }
}
