namespace Library.Domain.Tests;

public class InventoryTests
{
    [Fact]
    public void OnHand_IsTheSumOfTheLedger()
    {
        var (store, _, title, _) = Desk.Single(copies: 3, unitCost: 80m);

        Assert.Equal(3, store.Ledger.Where(entry => entry.TitleId == title.Id).Sum(entry => entry.Quantity));
        Assert.Equal(3, StockLedger.OnHand(store, title.Id));
        Assert.Equal(240m, StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id)).Value);
    }

    [Fact]
    public void Receive_CreatesCopiesAndOneReceiptPerLine_AndCannotBeReceivedTwice()
    {
        var store = new LibraryStore();
        var today = Desk.Today;
        var first = CatalogService.AddTitle(store, "9780062316097", "Sapiens", "Yuval Noah Harari", "History", 2011, today);
        var second = CatalogService.AddTitle(store, "9780593135204", "Project Hail Mary", "Andy Weir", "Science Fiction", 2021, today);
        var vendor = InventoryService.AddVendor(store, "Fully Booked", "desk@example.com");
        var order = InventoryService.PlaceOrder(
            store,
            vendor.Id,
            today.AddDays(-2),
            [new OrderLine(first.Id, 2, 799m), new OrderLine(second.Id, 1, 699m)]);

        var copies = InventoryService.Receive(store, order.Id, today, CopyCondition.New);

        Assert.Equal(3, copies.Count);
        Assert.Equal(PurchaseOrderStatus.Received, order.Status);
        Assert.Equal(2, store.Ledger.Count(entry => entry.Type == LedgerEntryType.Receipt));
        Assert.All(store.Ledger, entry => Assert.True(entry.Quantity > 0));
        Assert.Equal(2, StockLedger.OnHand(store, first.Id));
        Assert.Equal(1, StockLedger.OnHand(store, second.Id));
        Desk.AssertStockMatchesCopies(store);

        var copyCount = store.Copies.Count;
        var ledgerCount = store.Ledger.Count;
        var exception = Assert.Throws<DomainException>(() =>
            InventoryService.Receive(store, order.Id, today, CopyCondition.New));

        Assert.Contains("already received", exception.Message);
        Assert.Equal(copyCount, store.Copies.Count);
        Assert.Equal(ledgerCount, store.Ledger.Count);
    }

    [Fact]
    public void PlaceOrder_RejectsABadLine_BeforeTheOrderExists()
    {
        var (store, _, _, _) = Desk.Single();
        var vendor = store.Vendors[0];
        var before = store.PurchaseOrders.Count;

        Assert.Throws<DomainException>(() =>
            InventoryService.PlaceOrder(store, vendor.Id, Desk.Today, [new OrderLine(Guid.NewGuid(), 1, 10m)]));

        Assert.Equal(before, store.PurchaseOrders.Count);
    }

    [Fact]
    public void WeightedAverage_ReplaysReceiptsAndWriteOffs()
    {
        var store = new LibraryStore();
        var title = CatalogService.AddTitle(store, "9781449373320", "Designing Data-Intensive Applications", "Martin Kleppmann", "Technology", 2017, Desk.Today);
        var vendor = InventoryService.AddVendor(store, "Aklat Trade", "sales@example.com");
        var first = InventoryService.PlaceOrder(store, vendor.Id, Desk.Today.AddDays(-4), [new OrderLine(title.Id, 2, 100m)]);
        var cheap = InventoryService.Receive(store, first.Id, Desk.Today.AddDays(-3), CopyCondition.New);
        var second = InventoryService.PlaceOrder(store, vendor.Id, Desk.Today.AddDays(-2), [new OrderLine(title.Id, 2, 200m)]);
        InventoryService.Receive(store, second.Id, Desk.Today.AddDays(-1), CopyCondition.New);

        var member = MemberService.Register(store, "Liza Mendoza", MembershipTier.Staff, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);
        var loan = CirculationService.Issue(store, member.Id, cheap[0].Barcode, Desk.Today);
        CirculationService.Return(store, loan.Id, ReturnDisposition.Lost, Desk.Today);

        var position = StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id));
        Assert.Equal(3, position.OnHand);
        Assert.Equal(450m, position.Value);
        Assert.Equal(150m, position.AverageCost);
        Assert.Equal(3, store.Copies.Count(copy => copy.Status != CopyStatus.WrittenOff));
        Desk.AssertStockMatchesCopies(store);
    }

    [Fact]
    public void NegativeAdjustment_IsANewLedgerEntry_AndCannotPassAvailableCopies()
    {
        var (store, member, title, copy) = Desk.Single(copies: 2);
        var other = store.Copies.Single(item => item.Id != copy.Id);
        CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);
        var ledgerBefore = store.Ledger.Count;

        var rejected = Assert.Throws<DomainException>(() =>
            InventoryService.Adjust(store, title.Id, -2, 0m, "Count was short.", Desk.Today, CopyCondition.Good));

        Assert.Contains("Not enough available", rejected.Message);
        Assert.Equal(ledgerBefore, store.Ledger.Count);
        Assert.Equal(2, StockLedger.OnHand(store, title.Id));
        Assert.Equal(CopyStatus.OnLoan, copy.Status);
        Assert.Equal(CopyStatus.Available, other.Status);

        InventoryService.Adjust(store, title.Id, -1, 0m, "Count was short.", Desk.Today, CopyCondition.Good);

        Assert.Equal(ledgerBefore + 1, store.Ledger.Count);
        Assert.Equal(LedgerEntryType.Adjustment, store.Ledger[^1].Type);
        Assert.Equal(-1, store.Ledger[^1].Quantity);
        Assert.Equal(1, StockLedger.OnHand(store, title.Id));
        Assert.Equal(CopyStatus.WrittenOff, other.Status);
        Desk.AssertStockMatchesCopies(store);
    }

    [Fact]
    public void PositiveAdjustment_AddsCopiesAndValue()
    {
        var (store, _, title, _) = Desk.Single(copies: 1, unitCost: 100m);

        InventoryService.Adjust(store, title.Id, 2, 40m, "Found on the returns cart.", Desk.Today, CopyCondition.Fair);

        Assert.Equal(3, StockLedger.OnHand(store, title.Id));
        Assert.Equal(180m, StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id)).Value);
        Assert.Equal(3, store.Copies.Count);
        Assert.Equal(2, store.Ledger.Count);
    }

    [Fact]
    public void AddTitle_RejectsADuplicateIsbn()
    {
        var (store, _, _, _) = Desk.Single();

        var exception = Assert.Throws<DomainException>(() =>
            CatalogService.AddTitle(store, "978-0-13-235088-4", "Clean Code", "Robert C. Martin", "Technology", 2008, Desk.Today));

        Assert.Contains("ISBN", exception.Message);
        Assert.Single(store.Titles);
    }
}
