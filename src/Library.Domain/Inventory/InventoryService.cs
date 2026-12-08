namespace Library.Domain;

public static class InventoryService
{
    public static Vendor AddVendor(LibraryStore store, string name, string? contact)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Vendor name is required.");

        var vendor = new Vendor
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Contact = contact?.Trim() ?? ""
        };
        store.Vendors.Add(vendor);
        return vendor;
    }

    public static PurchaseOrder PlaceOrder(
        LibraryStore store,
        Guid vendorId,
        DateOnly orderedOn,
        IReadOnlyList<OrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(lines);
        _ = RequireVendor(store, vendorId);

        if (lines.Count == 0)
            throw new DomainException("Add at least one line to the purchase order.");

        foreach (var line in lines)
        {
            _ = CatalogService.Require(store, line.TitleId);
            if (line.Quantity < 1)
                throw new DomainException("Order quantity must be at least 1.");
            if (line.UnitCost < 0)
                throw new DomainException("Unit cost cannot be negative.");
        }

        var order = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            Number = $"PO-{1000 + store.PurchaseOrders.Count + 1}",
            VendorId = vendorId,
            OrderedOn = orderedOn,
            Status = PurchaseOrderStatus.Open,
            Lines = lines.Select(line => new PurchaseOrderLine
            {
                TitleId = line.TitleId,
                Quantity = line.Quantity,
                UnitCost = line.UnitCost
            }).ToList()
        };
        store.PurchaseOrders.Add(order);
        return order;
    }

    public static IReadOnlyList<Copy> Receive(
        LibraryStore store,
        Guid purchaseOrderId,
        DateOnly receivedOn,
        CopyCondition condition)
    {
        ArgumentNullException.ThrowIfNull(store);
        var order = RequireOrder(store, purchaseOrderId);

        if (order.Status != PurchaseOrderStatus.Open)
            throw new DomainException("This purchase order is already received.");
        if (receivedOn < order.OrderedOn)
            throw new DomainException("Received date cannot be before the order date.");
        if (!Enum.IsDefined(condition))
            throw new DomainException("Choose a condition for the copies received.");
        if (order.Lines.Count == 0)
            throw new DomainException("Purchase order has no lines.");

        foreach (var line in order.Lines)
        {
            _ = CatalogService.Require(store, line.TitleId);
            if (line.Quantity < 1)
                throw new DomainException("Receipt quantity must be at least 1.");
            if (line.UnitCost < 0)
                throw new DomainException("Unit cost cannot be negative.");
        }

        var created = new List<Copy>();
        foreach (var line in order.Lines)
        {
            for (var i = 0; i < line.Quantity; i++)
                created.Add(AddCopy(store, line.TitleId, condition));

            Append(
                store,
                line.TitleId,
                LedgerEntryType.Receipt,
                line.Quantity,
                line.UnitCost,
                receivedOn,
                order.VendorId,
                order.Id,
                null,
                order.Number,
                $"Receipt {order.Number}");
        }

        order.Status = PurchaseOrderStatus.Received;
        order.ReceivedOn = receivedOn;
        return created;
    }

    public static void Adjust(
        LibraryStore store,
        Guid titleId,
        int quantity,
        decimal unitCost,
        string reason,
        DateOnly occurredOn,
        CopyCondition condition)
    {
        ArgumentNullException.ThrowIfNull(store);
        _ = CatalogService.Require(store, titleId);

        if (quantity == 0)
            throw new DomainException("Adjustment quantity cannot be zero. Post the correction as a new entry.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("An adjustment needs a reason.");
        if (!Enum.IsDefined(condition))
            throw new DomainException("Choose a condition.");

        var note = reason.Trim();
        if (quantity > 0)
        {
            if (unitCost < 0)
                throw new DomainException("Unit cost cannot be negative.");

            for (var i = 0; i < quantity; i++)
                AddCopy(store, titleId, condition);

            Append(store, titleId, LedgerEntryType.Adjustment, quantity, unitCost, occurredOn, null, null, null, "", note);
            return;
        }

        var remove = -quantity;
        var available = store.Copies
            .Where(copy => copy.TitleId == titleId && copy.Status == CopyStatus.Available)
            .Take(remove)
            .ToList();
        if (available.Count < remove)
            throw new DomainException("Not enough available copies to adjust out. Copies on loan stay on the ledger until they are returned or written off.");

        foreach (var copy in available)
            copy.Status = CopyStatus.WrittenOff;

        Append(store, titleId, LedgerEntryType.Adjustment, quantity, 0m, occurredOn, null, null, null, "", note);
    }

    public static void WriteOffAvailable(LibraryStore store, Guid copyId, DateOnly asOf, string? reason)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A write-off needs a reason.");

        var copy = store.Copies.SingleOrDefault(item => item.Id == copyId)
            ?? throw new DomainException("Copy not found.");
        if (copy.Status == CopyStatus.OnLoan || store.Loans.Any(loan => loan.CopyId == copy.Id && loan.IsOpen))
            throw new DomainException("Return this copy before writing it off.");
        if (copy.Status == CopyStatus.InRepair)
            throw new DomainException("Write off a copy in repair from the repair queue.");
        if (copy.Status != CopyStatus.Available)
            throw new DomainException("Only a copy on the shelf can be written off this way.");

        AppendWriteOff(store, copy, asOf, Guid.Empty, reason.Trim());
    }

    internal static void AppendWriteOff(LibraryStore store, Copy copy, DateOnly occurredOn, Guid loanId, string note)
    {
        if (StockLedger.OnHand(store, copy.TitleId) < 1)
            throw new DomainException("On-hand stock for this title is already zero, so it cannot be written off.");

        copy.Status = CopyStatus.WrittenOff;
        Append(
            store,
            copy.TitleId,
            LedgerEntryType.WriteOff,
            -1,
            0m,
            occurredOn,
            null,
            null,
            copy.Id,
            loanId.ToString(),
            note);
    }

    private static Copy AddCopy(LibraryStore store, Guid titleId, CopyCondition condition)
    {
        var copy = new Copy
        {
            Id = Guid.NewGuid(),
            TitleId = titleId,
            Barcode = NextBarcode(store),
            Condition = condition,
            Status = CopyStatus.Available
        };
        store.Copies.Add(copy);
        return copy;
    }

    private static string NextBarcode(LibraryStore store)
    {
        var number = store.Copies.Count + 1;
        while (store.Copies.Any(copy => string.Equals(copy.Barcode, $"AR{number:00000}", StringComparison.OrdinalIgnoreCase)))
            number++;
        return $"AR{number:00000}";
    }

    internal static void Append(
        LibraryStore store,
        Guid titleId,
        LedgerEntryType type,
        int quantity,
        decimal unitCost,
        DateOnly occurredOn,
        Guid? vendorId,
        Guid? purchaseOrderId,
        Guid? copyId,
        string reference,
        string note)
    {
        store.Ledger.Add(new StockLedgerEntry
        {
            Id = Guid.NewGuid(),
            Sequence = store.NextLedgerSequence(),
            TitleId = titleId,
            Type = type,
            Quantity = quantity,
            UnitCost = unitCost,
            OccurredOn = occurredOn,
            VendorId = vendorId,
            PurchaseOrderId = purchaseOrderId,
            CopyId = copyId,
            Reference = reference,
            Note = note
        });
    }

    private static Vendor RequireVendor(LibraryStore store, Guid vendorId) =>
        store.Vendors.SingleOrDefault(vendor => vendor.Id == vendorId)
        ?? throw new DomainException("Vendor not found.");

    private static PurchaseOrder RequireOrder(LibraryStore store, Guid purchaseOrderId) =>
        store.PurchaseOrders.SingleOrDefault(order => order.Id == purchaseOrderId)
        ?? throw new DomainException("Purchase order not found.");
}
