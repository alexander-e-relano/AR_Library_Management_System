using System.Security.Cryptography;

namespace Library.Domain.Access;

public static class Pbkdf2Sha256
{
    public static byte[] Derive(string password, byte[] salt, int iterations, int length)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            length);
    }
}
