namespace Library.Domain.Access;

/// <summary>
/// Checks a presented password against a stored hash.
/// A future ASP.NET Core Identity backend replaces this with a server-side check.
/// </summary>
public interface ICredentialVerifier
{
    bool Verify(PasswordRecord account, string username, string password);
}
