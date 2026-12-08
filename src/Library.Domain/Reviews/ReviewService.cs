namespace Library.Domain;

public static class ReviewService
{
    public const int MinHeadlineLength = 3;
    public const int MaxHeadlineLength = 80;
    public const int MinBodyLength = 20;
    public const int MaxBodyLength = 1000;

    public static IReadOnlyList<ReviewFieldError> Check(
        LibraryStore store,
        Guid titleId,
        Guid memberId,
        int rating,
        string? headline,
        string? body)
    {
        ArgumentNullException.ThrowIfNull(store);
        var errors = new List<ReviewFieldError>();

        if (store.Titles.All(title => title.Id != titleId))
            errors.Add(new ReviewFieldError("title", "Title not found."));
        if (memberId == Guid.Empty || store.Members.All(member => member.Id != memberId))
            errors.Add(new ReviewFieldError("member", "Choose a member."));
        if (rating is < 1 or > 5)
            errors.Add(new ReviewFieldError("rating", "Choose a rating from 1 to 5."));

        var cleanHeadline = headline?.Trim() ?? "";
        if (cleanHeadline.Length < MinHeadlineLength)
            errors.Add(new ReviewFieldError("headline", "A review title needs at least 3 characters."));
        else if (cleanHeadline.Length > MaxHeadlineLength)
            errors.Add(new ReviewFieldError("headline", "The review title must be 80 characters or fewer."));

        var cleanBody = body?.Trim() ?? "";
        if (cleanBody.Length < MinBodyLength)
            errors.Add(new ReviewFieldError("body", "The review must be at least 20 characters."));
        else if (cleanBody.Length > MaxBodyLength)
            errors.Add(new ReviewFieldError("body", "The review must be 1000 characters or fewer."));

        if (errors.Count == 0 &&
            store.Reviews.Any(review => review.TitleId == titleId && review.MemberId == memberId))
            errors.Add(new ReviewFieldError("member", "This member has already reviewed this title."));

        return errors;
    }

    public static Review Add(
        LibraryStore store,
        Guid titleId,
        Guid memberId,
        int rating,
        string headline,
        string body,
        DateOnly writtenOn)
    {
        var errors = Check(store, titleId, memberId, rating, headline, body);
        if (errors.Count > 0)
            throw new DomainException(errors[0].Message);

        var review = new Review
        {
            Id = Guid.NewGuid(),
            TitleId = titleId,
            MemberId = memberId,
            Rating = rating,
            Headline = headline.Trim(),
            Body = body.Trim(),
            WrittenOn = writtenOn
        };
        store.Reviews.Add(review);
        return review;
    }

    public static RatingSummary Summary(LibraryStore store, Guid titleId)
    {
        ArgumentNullException.ThrowIfNull(store);
        return RatingSummary.Aggregate(store.Reviews.Where(review => review.TitleId == titleId));
    }

    public static IReadOnlyList<Review> List(LibraryStore store, Guid titleId, ReviewSort sort)
    {
        ArgumentNullException.ThrowIfNull(store);
        var reviews = store.Reviews.Where(review => review.TitleId == titleId);
        reviews = sort switch
        {
            ReviewSort.Highest => reviews.OrderByDescending(review => review.Rating).ThenByDescending(review => review.WrittenOn),
            ReviewSort.Lowest => reviews.OrderBy(review => review.Rating).ThenByDescending(review => review.WrittenOn),
            _ => reviews.OrderByDescending(review => review.WrittenOn).ThenByDescending(review => review.Id)
        };
        return reviews.ToList();
    }
}
