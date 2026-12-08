namespace Library.Domain;

public enum PurchaseOrderStatus
{
    Open,
    Received
}

public sealed class PurchaseOrder
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public Guid VendorId { get; set; }
    public DateOnly OrderedOn { get; set; }
    public DateOnly? ReceivedOn { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public List<PurchaseOrderLine> Lines { get; set; } = [];
}

public sealed class PurchaseOrderLine
{
    public Guid TitleId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
}

public sealed record OrderLine(Guid TitleId, int Quantity, decimal UnitCost);
