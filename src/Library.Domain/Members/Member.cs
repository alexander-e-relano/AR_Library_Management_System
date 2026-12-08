namespace Library.Domain;

public enum MembershipTier
{
    Standard,
    Student,
    Staff
}

public enum MemberStatus
{
    Active,
    Expired
}

public sealed class Member
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public MembershipTier Tier { get; set; }
    public MemberStatus Status { get; set; }
    public DateOnly JoinedOn { get; set; }
    public DateOnly ExpiresOn { get; set; }

    public bool CanBorrow(DateOnly asOf) =>
        Status == MemberStatus.Active && ExpiresOn >= asOf;
}
