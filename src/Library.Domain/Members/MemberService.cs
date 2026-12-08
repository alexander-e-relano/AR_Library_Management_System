namespace Library.Domain;

public static class MemberService
{
    public static Member Register(
        LibraryStore store,
        string name,
        MembershipTier tier,
        DateOnly joinedOn,
        DateOnly expiresOn,
        DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Member name is required.");
        if (!Enum.IsDefined(tier))
            throw new DomainException("Choose a membership tier.");
        if (expiresOn < joinedOn)
            throw new DomainException("Expiry cannot be before the join date.");

        var member = new Member
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Tier = tier,
            JoinedOn = joinedOn,
            ExpiresOn = expiresOn,
            Status = expiresOn < asOf ? MemberStatus.Expired : MemberStatus.Active
        };
        store.Members.Add(member);
        return member;
    }

    public static void Expire(LibraryStore store, Guid memberId, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        var member = Require(store, memberId);
        if (store.Loans.Any(loan => loan.MemberId == memberId && loan.ReturnedOn is null))
            throw new DomainException("Return this member's open loans before expiring the membership.");

        member.Status = MemberStatus.Expired;
        if (member.ExpiresOn >= asOf)
            member.ExpiresOn = asOf.AddDays(-1);
    }

    public static void Renew(LibraryStore store, Guid memberId, DateOnly expiresOn, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        var member = Require(store, memberId);
        if (expiresOn < asOf)
            throw new DomainException("The new expiry must be today or later.");

        member.ExpiresOn = expiresOn;
        member.Status = MemberStatus.Active;
    }

    internal static Member Require(LibraryStore store, Guid memberId) =>
        store.Members.SingleOrDefault(member => member.Id == memberId)
        ?? throw new DomainException("Member not found.");
}
