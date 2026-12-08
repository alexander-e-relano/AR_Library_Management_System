namespace Library.Domain;

public enum LedgerEntryType
{
    Receipt,
    Adjustment,
    WriteOff,
    RepairOut,
    RepairIn
}

/// <summary>
/// One append-only stock movement. On-hand quantity is the sum of these quantities.
/// </summary>
public sealed class StockLedgerEntry
{
    public Guid Id { get; set; }
    public int Sequence { get; set; }
    public Guid TitleId { get; set; }
    public LedgerEntryType Type { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateOnly OccurredOn { get; set; }
    public Guid? VendorId { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public Guid? CopyId { get; set; }
    public string Reference { get; set; } = "";
    public string Note { get; set; } = "";
}
