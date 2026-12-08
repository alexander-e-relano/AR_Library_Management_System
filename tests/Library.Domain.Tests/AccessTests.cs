using System.Text;
using Library.Domain.Access;

namespace Library.Domain.Tests;

public class AccessTests
{
    private readonly ICredentialVerifier _verifier = new Pbkdf2CredentialVerifier();

    [Fact]
    public void Pbkdf2Sha256_MatchesTheKnownVector()
    {
        var derived = Pbkdf2Sha256.Derive("password", Encoding.ASCII.GetBytes("salt"), iterations: 1, length: 32);
        Assert.Equal("120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b", Convert.ToHexString(derived).ToLowerInvariant());
    }

    [Fact]
    public void Verifier_AcceptsTheRightPassword()
    {
        var account = Sample("correct-horse");
        Assert.True(_verifier.Verify(account, "admin", "correct-horse"));
    }

    [Fact]
    public void Verifier_RejectsTheWrongPassword()
    {
        var account = Sample("correct-horse");
        Assert.False(_verifier.Verify(account, "admin", "wrong-horse"));
        Assert.False(_verifier.Verify(account, "admin", ""));
    }

    [Fact]
    public void Verifier_RejectsADifferentUsername()
    {
        var account = Sample("correct-horse");
        Assert.False(_verifier.Verify(account, "Admin", "correct-horse"));
        Assert.False(_verifier.Verify(account, "other", "correct-horse"));
    }

    [Fact]
    public void Directory_StoresOnlyASlowHash()
    {
        var account = AdminDirectory.Administrator;
        Assert.Equal(PasswordRecord.Algorithm, "PBKDF2-SHA256");
        Assert.True(account.Iterations >= 100_000);
        Assert.Equal(16, Convert.FromBase64String(account.SaltBase64).Length);
        Assert.Equal(32, Convert.FromBase64String(account.HashBase64).Length);
        Assert.False(_verifier.Verify(account, "admin", "password"));
        Assert.False(_verifier.Verify(account, "admin", "correct-horse"));
    }

    [Fact]
    public void Lockout_StartsOnTheFifthFailure()
    {
        var now = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        var guard = LoginGuard.Fresh;
        for (var attempt = 1; attempt <= 4; attempt++)
            guard = guard.RegisterFailure(now);

        Assert.False(guard.IsLocked(now));
        Assert.Equal(4, guard.Failures);

        guard = guard.RegisterFailure(now);
        Assert.True(guard.IsLocked(now));
        Assert.Equal(30, guard.SecondsRemaining(now));
        Assert.Equal(now.AddSeconds(30), guard.LockedUntil);
    }

    [Fact]
    public void Lockout_DoesNotExtendWhileItIsActive()
    {
        var now = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        var guard = LoginGuard.Fresh;
        for (var attempt = 0; attempt < 5; attempt++)
            guard = guard.RegisterFailure(now);

        var during = guard.RegisterFailure(now.AddSeconds(10));
        Assert.Equal(guard.LockedUntil, during.LockedUntil);
        Assert.Equal(20, during.SecondsRemaining(now.AddSeconds(10)));
    }

    [Fact]
    public void Lockout_ResetsAfterItExpires()
    {
        var now = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        var guard = LoginGuard.Fresh;
        for (var attempt = 0; attempt < 5; attempt++)
            guard = guard.RegisterFailure(now);

        var later = now.AddSeconds(30);
        Assert.False(guard.IsLocked(later));
        var next = guard.RegisterFailure(later);
        Assert.Equal(1, next.Failures);
        Assert.False(next.IsLocked(later));
    }

    [Fact]
    public void Session_ExpiresEightHoursAfterIssue()
    {
        var issued = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        var session = AdminSession.Issue("admin", AdminRole.Administrator, issued);

        Assert.Equal(issued.AddHours(8), session.ExpiresAt);
        Assert.True(session.IsActive(issued.AddHours(8).AddTicks(-1)));
        Assert.False(session.IsActive(issued.AddHours(8)));
        Assert.False(session.IsActive(issued.AddHours(8).AddMinutes(1)));
    }

    private static PasswordRecord Sample(string password)
    {
        var salt = Encoding.ASCII.GetBytes("testsalt-not-production");
        var hash = Pbkdf2Sha256.Derive(password, salt, iterations: 1_000, length: 32);
        return new PasswordRecord("admin", AdminRole.Administrator, Convert.ToBase64String(salt), Convert.ToBase64String(hash), 1_000, 32);
    }
}
