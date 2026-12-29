using System.Security.Cryptography;
using System.Text;

namespace MyApi.Services;

public interface IEncryptionService
{
    byte[] Encrypt(string plaintext);
    string Decrypt(byte[] payload);
    string ComputeBlindIndex(string value);
}

/// <summary>
/// Application-level AES-256-GCM authenticated encryption with self-describing key versioning
/// so keys can rotate seamlessly without downtime or extra database columns.
///
/// Envelope layout:
///   [1 byte version = 0x01][1 byte keyIdLen][keyId UTF-8][12 bytes nonce][16 bytes tag][ciphertext]
///
/// Configuration (via `dotnet user-secrets` / Vault / environment variables — NEVER in DB or git):
///   Encryption:ActiveKeyId = "v1"
///   Encryption:Keys:v1     = Base64(32-byte key)
///   Encryption:Keys:v2     = Base64(32-byte key)   (during rotation)
///   Encryption:BlindIndexKey = Base64(32-byte HMAC key)
/// </summary>
public sealed class AesGcmEncryptionService : IEncryptionService
{
    private const byte EnvelopeVersion = 0x01;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly string _activeKeyId;
    private readonly Dictionary<string, byte[]> _keys;
    private readonly byte[] _blindIndexKey;

    public AesGcmEncryptionService(IConfiguration config)
    {
        _activeKeyId = config["Encryption:ActiveKeyId"] ?? "v1";
        _keys = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        foreach (var child in config.GetSection("Encryption:Keys").GetChildren())
        {
            if (string.IsNullOrWhiteSpace(child.Value)) continue;
            var keyBytes = Convert.FromBase64String(child.Value);
            if (keyBytes.Length != 32)
                throw new InvalidOperationException($"Encryption:Keys:{child.Key} must decode to exactly 32 bytes (256-bit).");
            _keys[child.Key] = keyBytes;
        }

        if (!_keys.ContainsKey(_activeKeyId))
            throw new InvalidOperationException(
                $"Encryption:Keys:{_activeKeyId} is not configured. Set it via `dotnet user-secrets` or environment variables.");

        var blindKeyB64 = config["Encryption:BlindIndexKey"];
        if (string.IsNullOrWhiteSpace(blindKeyB64))
            throw new InvalidOperationException(
                "Encryption:BlindIndexKey is not configured. Set a base64 32-byte key via `dotnet user-secrets` or environment variables.");

        _blindIndexKey = Convert.FromBase64String(blindKeyB64);
        if (_blindIndexKey.Length < 32)
            throw new InvalidOperationException("Encryption:BlindIndexKey must decode to at least 32 bytes.");
    }

    public byte[] Encrypt(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        var keyIdBytes = Encoding.UTF8.GetBytes(_activeKeyId);
        if (keyIdBytes.Length is 0 or > 255)
            throw new InvalidOperationException("Active encryption key ID must be 1..255 UTF-8 bytes.");

        var key = _keys[_activeKeyId];
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using var aesGcm = new AesGcm(key, TagSize);
        aesGcm.Encrypt(nonce, plaintextBytes, ciphertext, tag, associatedData: keyIdBytes);

        var output = new byte[2 + keyIdBytes.Length + NonceSize + TagSize + ciphertext.Length];
        var span = output.AsSpan();
        span[0] = EnvelopeVersion;
        span[1] = (byte)keyIdBytes.Length;
        var offset = 2;
        keyIdBytes.CopyTo(span[offset..]);
        offset += keyIdBytes.Length;
        nonce.CopyTo(span[offset..]);
        offset += NonceSize;
        tag.CopyTo(span[offset..]);
        offset += TagSize;
        ciphertext.CopyTo(span[offset..]);

        CryptographicOperations.ZeroMemory(plaintextBytes);
        return output;
    }

    public string Decrypt(byte[] payload)
    {
        if (payload is null || payload.Length < 2 + 1 + NonceSize + TagSize)
            throw new CryptographicException("Invalid encrypted envelope.");

        var span = payload.AsSpan();
        if (span[0] != EnvelopeVersion)
            throw new CryptographicException($"Unsupported envelope version: {span[0]}.");

        var keyIdLen = span[1];
        if (keyIdLen == 0 || payload.Length < 2 + keyIdLen + NonceSize + TagSize)
            throw new CryptographicException("Truncated encryption envelope.");

        var offset = 2;
        var keyIdBytes = span.Slice(offset, keyIdLen);
        var keyId = Encoding.UTF8.GetString(keyIdBytes);
        offset += keyIdLen;

        if (!_keys.TryGetValue(keyId, out var key))
            throw new CryptographicException($"Encryption key '{keyId}' is not available for decryption.");

        var nonce = span.Slice(offset, NonceSize);
        offset += NonceSize;
        var tag = span.Slice(offset, TagSize);
        offset += TagSize;
        var ciphertext = span[offset..];

        var plaintextBytes = new byte[ciphertext.Length];
        using var aesGcm = new AesGcm(key, TagSize);
        aesGcm.Decrypt(nonce, ciphertext, tag, plaintextBytes, associatedData: keyIdBytes);

        try
        {
            return Encoding.UTF8.GetString(plaintextBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintextBytes);
        }
    }

    /// <summary>
    /// Keyed HMAC-SHA256 blind index for exact uniqueness lookups (never raw SHA-256 of numeric IDs).
    /// Returns 64 lowercase hex characters matching `users.national_nrp_code_hash VARCHAR(64)`.
    /// </summary>
    public string ComputeBlindIndex(string value)
    {
        var normalized = value.Trim().ToUpperInvariant();
        var mac = HMACSHA256.HashData(_blindIndexKey, Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexStringLower(mac);
    }
}
