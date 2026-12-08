namespace Library.Domain.Access;

/// <summary>An issued desk session. Absolute lifetime, checked against the caller's clock.</summary>
public sealed record AdminSession(string Username, AdminRole Role, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public static AdminSession Issue(string username, AdminRole role, DateTimeOffset now) =>
        new(username, role, now, now.Add(Lifetime));

    public bool IsActive(DateTimeOffset now) => now < ExpiresAt;
}
