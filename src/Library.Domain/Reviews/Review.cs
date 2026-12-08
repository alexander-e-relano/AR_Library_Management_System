namespace Library.Domain;

public sealed class Review
{
    public Guid Id { get; set; }
    public Guid TitleId { get; set; }
    public Guid MemberId { get; set; }
    public int Rating { get; set; }
    public string Headline { get; set; } = "";
    public string Body { get; set; } = "";
    public DateOnly WrittenOn { get; set; }
}

public enum ReviewSort
{
    Newest,
    Highest,
    Lowest
}

public readonly record struct RatingSummary(int Count, decimal Average, int Five, int Four, int Three, int Two, int One)
{
    public static RatingSummary Aggregate(IEnumerable<Review> reviews)
    {
        var list = reviews.ToList();
        if (list.Count == 0)
            return new RatingSummary(0, 0m, 0, 0, 0, 0, 0);

        var average = decimal.Round(list.Sum(review => (decimal)review.Rating) / list.Count, 1, MidpointRounding.AwayFromZero);
        return new RatingSummary(
            list.Count,
            average,
            list.Count(review => review.Rating == 5),
            list.Count(review => review.Rating == 4),
            list.Count(review => review.Rating == 3),
            list.Count(review => review.Rating == 2),
            list.Count(review => review.Rating == 1));
    }

    public int CountFor(int stars) => stars switch
    {
        5 => Five,
        4 => Four,
        3 => Three,
        2 => Two,
        1 => One,
        _ => 0
    };
}

public sealed record ReviewFieldError(string Field, string Message);
