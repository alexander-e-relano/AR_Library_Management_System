namespace Library.Domain;

/// <summary>Read-only figures derived from the append-only stock ledger.</summary>
public static class LedgerInsights
{
    public static int OnHand(LibraryStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.Ledger.Sum(entry => entry.Quantity);
    }

    public static int OnHand(LibraryStore store, Guid titleId) =>
        StockLedger.OnHand(store, titleId);

    public static IReadOnlyList<StockLedgerEntry> NewestFirst(LibraryStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.Ledger.OrderByDescending(entry => entry.Sequence).ToList();
    }
}
