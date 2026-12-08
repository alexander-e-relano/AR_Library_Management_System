namespace Library.Domain.Access;

/// <summary>Counts failed sign-ins and locks the desk after the attempt limit.</summary>
public sealed record LoginGuard(int Failures, DateTimeOffset? LockedUntil)
{
    public const int AttemptLimit = 5;
    public static readonly TimeSpan Lockout = TimeSpan.FromSeconds(30);
    public static LoginGuard Fresh { get; } = new(0, null);

    public bool IsLocked(DateTimeOffset now) => LockedUntil is { } until && now < until;

    public LoginGuard AfterExpiry(DateTimeOffset now) =>
        LockedUntil is { } until && now >= until ? Fresh : this;

    public LoginGuard RegisterFailure(DateTimeOffset now)
    {
        var ready = AfterExpiry(now);
        if (ready.IsLocked(now))
            return ready;

        var failures = ready.Failures + 1;
        if (failures >= AttemptLimit)
            return new LoginGuard(failures, now.Add(Lockout));

        return new LoginGuard(failures, null);
    }

    public int SecondsRemaining(DateTimeOffset now)
    {
        if (LockedUntil is not { } until || now >= until)
            return 0;

        var seconds = (int)Math.Ceiling((until - now).TotalSeconds);
        return seconds < 0 ? 0 : seconds;
    }
}
