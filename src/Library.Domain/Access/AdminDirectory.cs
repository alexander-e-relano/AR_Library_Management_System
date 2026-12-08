namespace Library.Domain.Access;

/// <summary>
/// The one desk administrator for this static demo.
/// Salt and hash only: the password is not in the repository.
/// </summary>
public static class AdminDirectory
{
    public const int Iterations = 100_000;

    public static readonly PasswordRecord Administrator = new(
        "admin",
        AdminRole.Administrator,
        "c3aKKRVpRLKCzH3P8fJrfg==",
        "lRMWMnT3aozDlEqOJKfxKtrgCg1ag3bkcZr+EAShNVk=",
        Iterations,
        32);
}
