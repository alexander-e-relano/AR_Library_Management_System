namespace Library.Domain;

public enum ChargeKind
{
    OverdueFine,
    Damage,
    Loss
}

public sealed class Charge
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public Guid LoanId { get; set; }
    public ChargeKind Kind { get; set; }
    public decimal Amount { get; set; }
    public DateOnly AssessedOn { get; set; }
    public string Description { get; set; } = "";
}
