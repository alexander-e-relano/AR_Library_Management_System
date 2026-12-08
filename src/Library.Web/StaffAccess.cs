using System.Globalization;
using Library.Domain.Access;
using Microsoft.JSInterop;

namespace Library.Web;

public enum LoginStatus
{
    Success,
    Rejected,
    Locked
}

public readonly record struct LoginResult(LoginStatus Status, int SecondsRemaining)
{
    public static LoginResult Success { get; } = new(LoginStatus.Success, 0);
    public static LoginResult Rejected { get; } = new(LoginStatus.Rejected, 0);
    public static LoginResult Locked(int seconds) => new(LoginStatus.Locked, seconds);
}

public sealed class StaffAccess
{
    public const string SessionKey = "ar-library-admin-session";
    public const string GuardKey = "ar-library-admin-guard";

    private readonly IJSRuntime _js;
    private readonly ICredentialVerifier _verifier;

    public StaffAccess(IJSRuntime js, ICredentialVerifier verifier)
    {
        _js = js;
        _verifier = verifier;
    }

    public AdminSession? Current { get; private set; }

    public void Restore()
    {
        if (_js is not IJSInProcessRuntime sync)
            return;

        Current = ReadSession(sync);
        if (Current is { } session && !session.IsActive(DateTimeOffset.UtcNow))
        {
            Current = null;
            sync.InvokeVoid("arLibrary.sessionRemove", SessionKey);
        }
    }

    public LoginResult TrySignIn(string username, string password)
    {
        if (_js is not IJSInProcessRuntime sync)
            return LoginResult.Rejected;

        var now = DateTimeOffset.UtcNow;
        var guard = ReadGuard(sync).AfterExpiry(now);
        if (guard.IsLocked(now))
            return LoginResult.Locked(guard.SecondsRemaining(now));

        var accepted = _verifier.Verify(AdminDirectory.Administrator, username, password);
        if (!accepted)
        {
            guard = guard.RegisterFailure(now);
            WriteGuard(sync, guard);
            return guard.IsLocked(now)
                ? LoginResult.Locked(guard.SecondsRemaining(now))
                : LoginResult.Rejected;
        }

        WriteGuard(sync, LoginGuard.Fresh);
        var session = AdminSession.Issue(AdminDirectory.Administrator.Username, AdminDirectory.Administrator.Role, now);
        Current = session;
        sync.InvokeVoid("arLibrary.sessionSave", SessionKey, WriteSession(session));
        return LoginResult.Success;
    }

    public void SignOut()
    {
        Current = null;
        if (_js is IJSInProcessRuntime sync)
            sync.InvokeVoid("arLibrary.sessionRemove", SessionKey);
    }

    public LoginGuard PeekGuard()
    {
        if (_js is not IJSInProcessRuntime sync)
            return LoginGuard.Fresh;

        return ReadGuard(sync).AfterExpiry(DateTimeOffset.UtcNow);
    }

    private static AdminSession? ReadSession(IJSInProcessRuntime sync)
    {
        var raw = sync.Invoke<string?>("arLibrary.sessionLoad", SessionKey);
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var parts = raw.Split('\n');
        if (parts.Length != 4)
            return null;
        if (!Enum.TryParse<AdminRole>(parts[1], out var role))
            return null;
        if (!DateTimeOffset.TryParse(parts[2], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var issued)
            || !DateTimeOffset.TryParse(parts[3], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expires))
            return null;

        return new AdminSession(parts[0], role, issued, expires);
    }

    private static string WriteSession(AdminSession session) =>
        string.Join('\n', session.Username, session.Role.ToString(), session.IssuedAt.ToString("O"), session.ExpiresAt.ToString("O"));

    private static LoginGuard ReadGuard(IJSInProcessRuntime sync)
    {
        var raw = sync.Invoke<string?>("arLibrary.sessionLoad", GuardKey);
        if (string.IsNullOrWhiteSpace(raw))
            return LoginGuard.Fresh;

        var parts = raw.Split('\n');
        if (parts.Length == 0 || !int.TryParse(parts[0], out var failures))
            return LoginGuard.Fresh;

        DateTimeOffset? until = parts.Length > 1 && DateTimeOffset.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed) ? parsed : null;
        return new LoginGuard(failures, until);
    }

    private static void WriteGuard(IJSInProcessRuntime sync, LoginGuard guard)
    {
        var until = guard.LockedUntil?.ToString("O") ?? "";
        sync.InvokeVoid("arLibrary.sessionSave", GuardKey, guard.Failures + "\n" + until);
    }
}
