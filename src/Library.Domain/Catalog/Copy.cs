namespace Library.Domain;

public enum CopyCondition
{
    New,
    Good,
    Fair,
    Poor
}

public enum CopyStatus
{
    Available,
    OnLoan,
    InRepair,
    WrittenOff
}

public sealed class Copy
{
    public Guid Id { get; set; }
    public Guid TitleId { get; set; }
    public string Barcode { get; set; } = "";
    public CopyCondition Condition { get; set; }
    public CopyStatus Status { get; set; }
}
