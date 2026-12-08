using System.Security.Cryptography;
using System.Text;

namespace Library.Domain.Access;

public sealed class Pbkdf2CredentialVerifier : ICredentialVerifier
{
    public bool Verify(PasswordRecord account, string username, string password)
    {
        byte[] expected;
        byte[] salt;
        try
        {
            expected = Convert.FromBase64String(account.HashBase64);
            salt = Convert.FromBase64String(account.SaltBase64);
        }
        catch (FormatException)
        {
            return false;
        }

        if (account.Iterations < 1 || salt.Length == 0 || expected.Length == 0)
            return false;

        var actual = Pbkdf2Sha256.Derive(password ?? "", salt, account.Iterations, expected.Length);
        var passwordMatch = CryptographicOperations.FixedTimeEquals(expected, actual);
        var userMatch = FixedEquals(account.Username, (username ?? "").Trim());
        return passwordMatch && userMatch;
    }

    private static bool FixedEquals(string left, string right)
    {
        Span<byte> a = stackalloc byte[64];
        Span<byte> b = stackalloc byte[64];
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        leftBytes.AsSpan(0, Math.Min(leftBytes.Length, a.Length)).CopyTo(a);
        rightBytes.AsSpan(0, Math.Min(rightBytes.Length, b.Length)).CopyTo(b);
        return CryptographicOperations.FixedTimeEquals(a, b) && leftBytes.Length == rightBytes.Length;
    }
}
