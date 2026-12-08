namespace Library.Domain;

public sealed class Payment
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaidOn { get; set; }
    public string Note { get; set; } = "";
}

public sealed record AccountLine(DateOnly Date, string Description, decimal Debit, decimal Credit, decimal Balance);
