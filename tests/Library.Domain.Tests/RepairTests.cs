namespace Library.Domain.Tests;

public class RepairTests
{
    [Fact]
    public void SendToRepair_RejectsACopyOnLoan_WithoutChangingStock()
    {
        var (store, member, title, copy) = Desk.Single();
        CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);
        var onHand = StockLedger.OnHand(store, title.Id);

        var exception = Assert.Throws<DomainException>(() =>
            RepairService.SendToRepair(store, copy.Id, Desk.Today, "Torn spine"));

        Assert.Contains("on loan", exception.Message);
        Assert.Equal(onHand, StockLedger.OnHand(store, title.Id));
        Assert.Equal(CopyStatus.OnLoan, copy.Status);
        Assert.Empty(store.Repairs);
    }

    [Fact]
    public void Issue_RejectsACopyInRepair()
    {
        var (store, member, title, copy) = Desk.Single(copies: 2);
        RepairService.SendToRepair(store, copy.Id, Desk.Today, "Loose binding");

        var exception = Assert.Throws<DomainException>(() =>
            CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today));

        Assert.Contains("in repair", exception.Message);
        Assert.Equal(CopyStatus.InRepair, copy.Status);
        Assert.Empty(store.Loans);
        var availability = BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today);
        Assert.Equal(1, availability.Available);
        Assert.Equal(1, availability.OnHand);
        Assert.Equal(1, availability.InRepair);
        Assert.Equal("Available · 1 of 1", availability.Label);
    }

    [Fact]
    public void RepairCycle_LeavesTheShelfAndComesBackAtTheSameValue()
    {
        var (store, _, title, copy) = Desk.Single(copies: 2, unitCost: 100m);
        var before = StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id));

        var order = RepairService.SendToRepair(store, copy.Id, Desk.Today, "Loose binding");
        Assert.Equal(RepairStage.Queued, order.Stage);
        Assert.Equal(1, StockLedger.OnHand(store, title.Id));
        Assert.Equal(AvailabilityState.InStock, BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today).State);

        Assert.Throws<DomainException>(() => RepairService.ReturnToShelf(store, order.Id, Desk.Today));
        Assert.Equal(RepairStage.Queued, order.Stage);

        RepairService.Advance(store, order.Id, Desk.Today);
        Assert.Equal(RepairStage.InRepair, order.Stage);
        RepairService.Advance(store, order.Id, Desk.Today);
        Assert.Equal(RepairStage.Ready, order.Stage);
        Assert.Throws<DomainException>(() => RepairService.Advance(store, order.Id, Desk.Today));

        RepairService.ReturnToShelf(store, order.Id, Desk.Today);

        Assert.Equal(CopyStatus.Available, copy.Status);
        Assert.Equal(RepairStage.Returned, order.Stage);
        Assert.Equal(4, order.Events.Count);
        var after = StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id));
        Assert.Equal(before.OnHand, after.OnHand);
        Assert.Equal(before.Value, after.Value);
        Assert.Equal("Available · 2 of 2", BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today).Label);
        Desk.AssertStockMatchesCopies(store);
    }

    [Fact]
    public void WriteOffFromRepair_DoesNotSubtractTheLedgerTwice()
    {
        var (store, _, title, copy) = Desk.Single();
        var order = RepairService.SendToRepair(store, copy.Id, Desk.Today, "Beyond repair");
        RepairService.Advance(store, order.Id, Desk.Today);
        RepairService.Advance(store, order.Id, Desk.Today);
        var onHand = StockLedger.OnHand(store, title.Id);

        RepairService.WriteOff(store, order.Id, Desk.Today, "Pages unbound");

        Assert.Equal(onHand, StockLedger.OnHand(store, title.Id));
        Assert.Equal(CopyStatus.WrittenOff, copy.Status);
        Assert.Equal(RepairStage.WrittenOff, order.Stage);
        Assert.Equal(AvailabilityState.NotInStock, BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today).State);
        Assert.Throws<DomainException>(() => RepairService.ReturnToShelf(store, order.Id, Desk.Today));
        Desk.AssertStockMatchesCopies(store);
    }

    [Fact]
    public void DamagedReturn_RemovesTheCopyFromLendableStock()
    {
        var (store, member, title, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today.AddDays(-1));

        var result = CirculationService.Return(store, loan.Id, ReturnDisposition.Damaged, Desk.Today);

        Assert.True(result.SentToRepair);
        Assert.Equal(CopyStatus.InRepair, copy.Status);
        Assert.Equal(0, StockLedger.OnHand(store, title.Id));
        Assert.Equal("In repair", BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today).Label);
        Assert.Equal(RepairStage.Queued, Assert.Single(store.Repairs).Stage);
    }
}
