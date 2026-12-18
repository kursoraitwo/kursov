using System.Security.Cryptography;

namespace ChildProduct.Server.Security;

public sealed record PasswordMaterial(byte[] Hash, byte[] Salt, int Iterations);

public static class PasswordHasher
{
    public const int Iterations = 210_000;
    public const int SaltLength = 16;
    public const int HashLength = 32;
    private static readonly byte[] DummySalt = new byte[SaltLength];

    public static PasswordMaterial Create(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltLength);
        return new PasswordMaterial(Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashLength), salt, Iterations);
    }

    public static bool Verify(string password, byte[]? hash, byte[]? salt, int iterations)
    {
        bool shapeValid = hash is { Length: HashLength } && salt is { Length: SaltLength } && iterations is >= 100_000 and <= 1_000_000;
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, shapeValid ? salt! : DummySalt, shapeValid ? iterations : Iterations, HashAlgorithmName.SHA256, HashLength);
        return shapeValid && CryptographicOperations.FixedTimeEquals(actual, hash!);
    }
}
