namespace Library.Domain.Access;

/// <summary>
/// A stored administrator credential. The password itself is never kept, only a PBKDF2-SHA256 hash.
/// </summary>
public sealed record PasswordRecord(
    string Username,
    AdminRole Role,
    string SaltBase64,
    string HashBase64,
    int Iterations,
    int HashLength)
{
    public const string Algorithm = "PBKDF2-SHA256";
}
