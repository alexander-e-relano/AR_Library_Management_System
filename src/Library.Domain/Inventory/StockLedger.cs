namespace Library.Domain;

public readonly record struct StockPosition(int OnHand, decimal AverageCost, decimal Value);

public static class StockLedger
{
    public static int OnHand(IEnumerable<StockLedgerEntry> entries) =>
        entries.Sum(entry => entry.Quantity);

    public static int OnHand(LibraryStore store, Guid titleId)
    {
        ArgumentNullException.ThrowIfNull(store);
        return OnHand(store.Ledger.Where(entry => entry.TitleId == titleId));
    }

    /// <summary>
    /// Replays the ledger in sequence order. Inbound lines add quantity at their unit cost.
    /// Outbound lines remove quantity at the running average. Average cost is never stored.
    /// </summary>
    public static StockPosition Position(IEnumerable<StockLedgerEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var quantity = 0;
        var value = 0m;
        foreach (var entry in entries.OrderBy(entry => entry.Sequence))
        {
            if (entry.Quantity > 0)
            {
                value += entry.Quantity * entry.UnitCost;
                quantity += entry.Quantity;
                continue;
            }

            if (entry.Quantity == 0)
                continue;

            var remove = -entry.Quantity;
            if (remove > quantity)
                throw new InvalidOperationException("Stock ledger quantity cannot fall below zero.");

            value -= remove * (value / quantity);
            quantity -= remove;
            if (quantity == 0)
                value = 0m;
        }

        var average = quantity == 0 ? 0m : value / quantity;
        return new StockPosition(quantity, average, value);
    }
}
