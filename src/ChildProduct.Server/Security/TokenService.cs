using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ChildProduct.Server.Security;

public sealed record TokenIdentity(int UserId, Guid Stamp, long ExpiresAt);

public sealed class TokenService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly byte[] _key;
    public int LifetimeHours { get; }

    public TokenService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        string? key = configuration["Auth:SigningKey"];
        if (string.IsNullOrWhiteSpace(key))
        {
            if (!environment.IsDevelopment()) throw new InvalidOperationException("Задайте Auth__SigningKey (не менее 32 байт) в окружении Production.");
            _key = RandomNumberGenerator.GetBytes(64);
        }
        else
        {
            _key = Encoding.UTF8.GetBytes(key);
            if (_key.Length < 32) throw new InvalidOperationException("Auth:SigningKey должен содержать не менее 32 байт.");
        }
        LifetimeHours = configuration.GetValue("Auth:LifetimeHours", 8);
        if (LifetimeHours is < 1 or > 168) throw new InvalidOperationException("Auth:LifetimeHours должен быть от 1 до 168.");
    }

    public (string Token, DateTime ExpiresAt) Create(int userId, Guid stamp)
    {
        long expires = DateTimeOffset.UtcNow.AddHours(LifetimeHours).ToUnixTimeSeconds();
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new TokenIdentity(userId, stamp, expires), Json);
        string encoded = Encode(payload);
        return ($"{encoded}.{Encode(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(encoded)))}", DateTimeOffset.FromUnixTimeSeconds(expires).UtcDateTime);
    }

    public TokenIdentity? Validate(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096) return null;
        string[] parts = token.Split('.');
        if (parts.Length != 2) return null;
        try
        {
            byte[] signature = Decode(parts[1]);
            if (signature.Length != 32 || !CryptographicOperations.FixedTimeEquals(signature, HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(parts[0])))) return null;
            TokenIdentity? identity = JsonSerializer.Deserialize<TokenIdentity>(Decode(parts[0]), Json);
            return identity is { UserId: > 0 } && identity.Stamp != Guid.Empty && identity.ExpiresAt > DateTimeOffset.UtcNow.ToUnixTimeSeconds() ? identity : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException or OverflowException) { return null; }
    }

    private static string Encode(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static byte[] Decode(string value)
    {
        string text = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(text.PadRight((text.Length + 3) / 4 * 4, '='));
    }
}
