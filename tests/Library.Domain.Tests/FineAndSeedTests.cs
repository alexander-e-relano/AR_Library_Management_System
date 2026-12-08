namespace Library.Domain.Tests;

public class FineAndSeedTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(-3, 0)]
    [InlineData(1, 10)]
    [InlineData(6, 60)]
    public void OverdueFine_IsDailyRateTimesDaysLate(int dayOffset, int expected)
    {
        var due = new DateOnly(2026, 3, 1);
        var fine = FineCalculator.OverdueFine(due, due.AddDays(dayOffset), 10m);
        Assert.Equal(expected, fine);
    }

    [Fact]
    public void DemoSeed_HoldsTheDeskRules()
    {
        var today = new DateOnly(2026, 12, 8);
        var store = DemoSeed.Create(today);

        Assert.Equal(30, store.Titles.Count);
        Assert.Equal(10, store.Members.Count);
        Assert.Equal(2, store.Members.Count(member => member.Status == MemberStatus.Expired));
        Assert.Contains(store.Ledger, entry => entry.Type == LedgerEntryType.Receipt);
        Assert.Contains(store.Ledger, entry => entry.Type == LedgerEntryType.Adjustment);
        Assert.Contains(store.Ledger, entry => entry.Type == LedgerEntryType.WriteOff);
        Assert.Contains(store.PurchaseOrders, order => order.Status == PurchaseOrderStatus.Open);
        Assert.True(store.Loans.Count(loan => loan.IsOpen) >= 5);
        Assert.True(LibraryQueries.Overdue(store, today).Count >= 3);
        Assert.Equal(20m, MemberAccounts.Balance(store, store.Members.Single(member => member.Name == "Liza Mendoza").Id));
        Assert.All(store.Members, member =>
            Assert.True(store.Loans.Count(loan => loan.MemberId == member.Id && loan.IsOpen) <= store.Policy.MaxOpenLoans));

        var open = store.Loans.Where(loan => loan.IsOpen).ToList();
        Assert.Equal(open.Count, open.Select(loan => loan.CopyId).Distinct().Count());
        foreach (var memberId in open.Select(loan => loan.MemberId).Distinct())
        {
            var titleIds = open
                .Where(loan => loan.MemberId == memberId)
                .Select(loan => store.Copies.Single(copy => copy.Id == loan.CopyId).TitleId);
            Assert.Equal(titleIds.Count(), titleIds.Distinct().Count());
        }

        Desk.AssertStockMatchesCopies(store);

        var expired = store.Members.Single(member => member.Name == "Bea Navarro");
        var available = store.Copies.First(copy => copy.Status == CopyStatus.Available);
        Assert.Throws<DomainException>(() => CirculationService.Issue(store, expired.Id, available.Barcode, today));
    }
}
