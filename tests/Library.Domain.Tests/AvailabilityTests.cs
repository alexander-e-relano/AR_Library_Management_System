namespace Library.Domain.Tests;

public class AvailabilityTests
{
    [Fact]
    public void Label_CountsFreeCopiesAgainstOnHand()
    {
        var (store, member, title, copy) = Desk.Single(copies: 4);
        CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);

        var availability = BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today);

        Assert.Equal(4, availability.OnHand);
        Assert.Equal(3, availability.Available);
        Assert.Equal(1, availability.OnLoan);
        Assert.Equal(AvailabilityState.InStock, availability.State);
        Assert.Equal("Available · 3 of 4", availability.Label);
    }

    [Fact]
    public void Label_WhenEveryCopyIsOut_NamesTheEarliestDueDate()
    {
        var (store, member, title, first) = Desk.Single(copies: 2);
        var second = store.Copies.Single(copy => copy.Id != first.Id);
        var other = MemberService.Register(
            store, "Paolo Reyes", MembershipTier.Standard, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);

        var earlier = CirculationService.Issue(store, member.Id, first.Barcode, Desk.Today.AddDays(-4));
        CirculationService.Issue(store, other.Id, second.Barcode, Desk.Today);

        var availability = BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today);

        Assert.Equal(AvailabilityState.AllOnLoan, availability.State);
        Assert.Equal(earlier.DueOn, availability.NextDue);
        Assert.Equal(
            "All on loan · next due " + earlier.DueOn.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture),
            availability.Label);
    }

    [Fact]
    public void Label_IsNotInStock_AfterTheLastCopyIsWrittenOff()
    {
        var (store, member, title, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today.AddDays(-2));
        CirculationService.Return(store, loan.Id, ReturnDisposition.Lost, Desk.Today);

        var availability = BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today);

        Assert.Equal(0, availability.OnHand);
        Assert.Equal(AvailabilityState.NotInStock, availability.State);
        Assert.Equal("Not in stock", availability.Label);
    }

    [Fact]
    public void ReturningTheLastCopy_MakesItAvailableAgain()
    {
        var (store, member, title, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);

        Assert.Equal(AvailabilityState.AllOnLoan, BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today).State);

        CirculationService.Return(store, loan.Id, ReturnDisposition.Good, Desk.Today);

        var availability = BrowseCatalog.AvailabilityFor(store, title.Id, Desk.Today);
        Assert.Equal(AvailabilityState.InStock, availability.State);
        Assert.Equal("Available · 1 of 1", availability.Label);
    }

    [Fact]
    public void Search_FiltersToCopiesThatCanBeBorrowed()
    {
        var store = Desk.Many(2, 1, out var member, out var copies);
        CirculationService.Issue(store, member.Id, copies[0].Barcode, Desk.Today);

        var available = BrowseCatalog.Search(store, Desk.Today, null, null, AvailabilityFilter.Available, BrowseSort.Title);
        var onLoan = BrowseCatalog.Search(store, Desk.Today, null, null, AvailabilityFilter.OnLoan, BrowseSort.Title);

        Assert.Single(available);
        Assert.Equal(copies[1].TitleId, available[0].TitleId);
        Assert.Single(onLoan);
        Assert.Equal(copies[0].TitleId, onLoan[0].TitleId);
    }

    [Fact]
    public void MostBorrowed_OrdersByLoanCount()
    {
        var store = Desk.Many(2, 2, out var member, out var copies);
        var other = MemberService.Register(
            store, "Andrea Lim", MembershipTier.Staff, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);
        var first = CirculationService.Issue(store, member.Id, copies[0].Barcode, Desk.Today.AddDays(-10));
        CirculationService.Return(store, first.Id, ReturnDisposition.Good, Desk.Today.AddDays(-1));
        CirculationService.Issue(store, other.Id, copies[0].Barcode, Desk.Today);
        CirculationService.Issue(store, member.Id, copies[2].Barcode, Desk.Today);

        var ranking = BrowseCatalog.MostBorrowed(store, Desk.Today);

        Assert.Equal(2, ranking[0].BorrowCount);
        Assert.Equal(copies[0].TitleId, ranking[0].TitleId);
        Assert.Equal(1, ranking[1].BorrowCount);
    }
}
