namespace Library.Domain.Tests;

public class ReviewTests
{
    [Fact]
    public void Add_RejectsARatingOutsideOneToFive_WithoutSaving()
    {
        var (store, member, title, _) = Desk.Single();

        var exception = Assert.Throws<DomainException>(() =>
            ReviewService.Add(store, title.Id, member.Id, 0, "Too low", "This body is long enough to count.", Desk.Today));

        Assert.Contains("1 to 5", exception.Message);
        Assert.Empty(store.Reviews);
    }

    [Fact]
    public void Add_RejectsAShortBody_AndAMissingHeadline()
    {
        var (store, member, title, _) = Desk.Single();

        var errors = ReviewService.Check(store, title.Id, member.Id, 4, "No", "Too short.");

        Assert.Contains(errors, error => error.Field == "headline");
        Assert.Contains(errors, error => error.Field == "body");
        Assert.Empty(store.Reviews);
    }

    [Fact]
    public void Add_AllowsOneReviewPerMemberPerTitle()
    {
        var (store, member, title, _) = Desk.Single();
        var other = MemberService.Register(store, "Paolo Reyes", MembershipTier.Standard, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);
        ReviewService.Add(store, title.Id, member.Id, 5, "Worth it", "I would lend this again without hesitating.", Desk.Today.AddDays(-2));

        var exception = Assert.Throws<DomainException>(() =>
            ReviewService.Add(store, title.Id, member.Id, 1, "Changed my mind", "A second review from the same person should not post.", Desk.Today));

        Assert.Contains("already reviewed", exception.Message);
        Assert.Single(store.Reviews);

        ReviewService.Add(store, title.Id, other.Id, 4, "Second reader", "Another member can still leave their own note.", Desk.Today);
        Assert.Equal(2, store.Reviews.Count);
    }

    [Fact]
    public void Summary_AveragesAndCountsTheDistribution()
    {
        var (store, member, title, _) = Desk.Single();
        var ratings = new[] { 5, 4, 5, 3 };
        var names = new[] { "Maria Santos", "Juan dela Cruz", "Andrea Lim", "Paolo Reyes" };
        for (var i = 0; i < ratings.Length; i++)
        {
            var reader = i == 0
                ? member
                : MemberService.Register(store, names[i], MembershipTier.Standard, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);
            ReviewService.Add(store, title.Id, reader.Id, ratings[i], $"Note {i}", "A review long enough to pass the minimum length.", Desk.Today.AddDays(-i));
        }

        var summary = ReviewService.Summary(store, title.Id);

        Assert.Equal(4, summary.Count);
        Assert.Equal(4.3m, summary.Average);
        Assert.Equal(2, summary.Five);
        Assert.Equal(1, summary.Four);
        Assert.Equal(1, summary.Three);
        Assert.Equal(0, summary.One);
    }

    [Fact]
    public void Summary_IsEmptyWhenNobodyHasReviewed()
    {
        var (store, _, title, _) = Desk.Single();
        var summary = ReviewService.Summary(store, title.Id);
        Assert.Equal(0, summary.Count);
        Assert.Equal(0m, summary.Average);
    }

    [Fact]
    public void List_CanSortNewestHighestOrLowest()
    {
        var (store, member, title, _) = Desk.Single();
        var second = MemberService.Register(store, "Liza Mendoza", MembershipTier.Staff, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);
        ReviewService.Add(store, title.Id, member.Id, 2, "Earlier", "The older review has the lower score here.", Desk.Today.AddDays(-5));
        ReviewService.Add(store, title.Id, second.Id, 5, "Later", "The newer review has the higher score here.", Desk.Today);

        var newest = ReviewService.List(store, title.Id, ReviewSort.Newest);
        var highest = ReviewService.List(store, title.Id, ReviewSort.Highest);
        var lowest = ReviewService.List(store, title.Id, ReviewSort.Lowest);

        Assert.Equal("Later", newest[0].Headline);
        Assert.Equal(5, highest[0].Rating);
        Assert.Equal(2, lowest[0].Rating);
    }
}
