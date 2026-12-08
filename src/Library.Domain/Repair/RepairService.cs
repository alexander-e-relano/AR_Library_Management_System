namespace Library.Domain;

public enum RepairStage
{
    Queued,
    InRepair,
    Ready,
    Returned,
    WrittenOff
}

public sealed class RepairOrder
{
    public Guid Id { get; set; }
    public Guid CopyId { get; set; }
    public Guid TitleId { get; set; }
    public RepairStage Stage { get; set; }
    public DateOnly OpenedOn { get; set; }
    public decimal HeldUnitCost { get; set; }
    public string Note { get; set; } = "";
    public List<RepairEvent> Events { get; set; } = [];

    public bool IsOpen => Stage is RepairStage.Queued or RepairStage.InRepair or RepairStage.Ready;
}

public sealed class RepairEvent
{
    public Guid Id { get; set; }
    public RepairStage Stage { get; set; }
    public DateOnly OccurredOn { get; set; }
    public string Note { get; set; } = "";
}

public static class RepairService
{
    public static RepairOrder SendToRepair(LibraryStore store, Guid copyId, DateOnly asOf, string? note)
    {
        ArgumentNullException.ThrowIfNull(store);
        var copy = RequireCopy(store, copyId);
        if (copy.Status == CopyStatus.OnLoan || store.Loans.Any(loan => loan.CopyId == copy.Id && loan.IsOpen))
            throw new DomainException("This copy is on loan. Return it before sending it to repair.");
        if (copy.Status == CopyStatus.WrittenOff)
            throw new DomainException("This copy has been written off.");
        if (copy.Status == CopyStatus.InRepair)
            throw new DomainException("This copy is already in repair.");
        if (copy.Status != CopyStatus.Available)
            throw new DomainException("Only a copy on the shelf can be sent to repair.");

        return Begin(store, copy, asOf, string.IsNullOrWhiteSpace(note) ? "Sent to repair" : note.Trim());
    }

    public static RepairOrder Advance(LibraryStore store, Guid repairId, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        var order = RequireOpen(store, repairId);
        var next = order.Stage switch
        {
            RepairStage.Queued => RepairStage.InRepair,
            RepairStage.InRepair => RepairStage.Ready,
            _ => throw new DomainException("This repair cannot be advanced. Return it to the shelf or write it off.")
        };
        order.Stage = next;
        order.Events.Add(Event(next, asOf, next == RepairStage.InRepair ? "Work started" : "Ready for the shelf"));
        return order;
    }

    public static void ReturnToShelf(LibraryStore store, Guid repairId, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        var order = RequireOpen(store, repairId);
        if (order.Stage != RepairStage.Ready)
            throw new DomainException("Finish the repair before returning the copy to the shelf.");

        var copy = RequireCopy(store, order.CopyId);
        InventoryService.Append(
            store,
            copy.TitleId,
            LedgerEntryType.RepairIn,
            1,
            order.HeldUnitCost,
            asOf,
            null,
            null,
            copy.Id,
            order.Id.ToString(),
            "Returned to the shelf from repair");
        copy.Status = CopyStatus.Available;
        order.Stage = RepairStage.Returned;
        order.Events.Add(Event(RepairStage.Returned, asOf, "Back on the shelf"));
    }

    public static void WriteOff(LibraryStore store, Guid repairId, DateOnly asOf, string? note)
    {
        ArgumentNullException.ThrowIfNull(store);
        var order = RequireOpen(store, repairId);
        var copy = RequireCopy(store, order.CopyId);
        var reason = string.IsNullOrWhiteSpace(note) ? "Could not be repaired" : note.Trim();
        InventoryService.Append(
            store,
            copy.TitleId,
            LedgerEntryType.WriteOff,
            0,
            0m,
            asOf,
            null,
            null,
            copy.Id,
            order.Id.ToString(),
            reason);
        copy.Status = CopyStatus.WrittenOff;
        order.Stage = RepairStage.WrittenOff;
        order.Events.Add(Event(RepairStage.WrittenOff, asOf, reason));
    }

    internal static RepairOrder Begin(LibraryStore store, Copy copy, DateOnly asOf, string note)
    {
        if (store.Loans.Any(loan => loan.CopyId == copy.Id && loan.IsOpen))
            throw new DomainException("This copy is on loan. Return it before sending it to repair.");
        if (store.Repairs.Any(order => order.CopyId == copy.Id && order.IsOpen))
            throw new DomainException("This copy is already in repair.");
        if (StockLedger.OnHand(store, copy.TitleId) < 1)
            throw new DomainException("On-hand stock for this title is already zero, so it cannot leave the shelf.");

        var held = StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == copy.TitleId)).AverageCost;
        InventoryService.Append(
            store,
            copy.TitleId,
            LedgerEntryType.RepairOut,
            -1,
            0m,
            asOf,
            null,
            null,
            copy.Id,
            "",
            note);
        copy.Status = CopyStatus.InRepair;

        var order = new RepairOrder
        {
            Id = Guid.NewGuid(),
            CopyId = copy.Id,
            TitleId = copy.TitleId,
            Stage = RepairStage.Queued,
            OpenedOn = asOf,
            HeldUnitCost = held,
            Note = note,
            Events = [Event(RepairStage.Queued, asOf, note)]
        };
        store.Repairs.Add(order);
        return order;
    }

    private static RepairOrder RequireOpen(LibraryStore store, Guid repairId)
    {
        var order = store.Repairs.SingleOrDefault(item => item.Id == repairId)
            ?? throw new DomainException("Repair order not found.");
        if (!order.IsOpen)
            throw new DomainException("This repair is already closed.");
        return order;
    }

    private static Copy RequireCopy(LibraryStore store, Guid copyId) =>
        store.Copies.SingleOrDefault(copy => copy.Id == copyId)
        ?? throw new DomainException("Copy not found.");

    private static RepairEvent Event(RepairStage stage, DateOnly asOf, string note) =>
        new()
        {
            Id = Guid.NewGuid(),
            Stage = stage,
            OccurredOn = asOf,
            Note = note
        };
}
