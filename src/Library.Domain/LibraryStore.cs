namespace Library.Domain;

/// <summary>
/// In-memory database for one library. Services mutate it only after every rule has passed.
/// A future API can load this graph from SQL Server, call the same services, and save.
/// </summary>
public sealed class LibraryStore
{
    public CirculationPolicy Policy { get; set; } = new();
    public List<Title> Titles { get; set; } = [];
    public List<Copy> Copies { get; set; } = [];
    public List<Vendor> Vendors { get; set; } = [];
    public List<PurchaseOrder> PurchaseOrders { get; set; } = [];
    public List<StockLedgerEntry> Ledger { get; set; } = [];
    public List<Member> Members { get; set; } = [];
    public List<Loan> Loans { get; set; } = [];
    public List<Charge> Charges { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
    public List<RepairOrder> Repairs { get; set; } = [];

    public int NextLedgerSequence() =>
        Ledger.Count == 0 ? 1 : Ledger.Max(entry => entry.Sequence) + 1;
}
