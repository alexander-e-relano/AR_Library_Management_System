namespace Library.Domain;

public enum AvailabilityFilter
{
    Any,
    Available,
    OnLoan,
    OutOfStock
}

public enum BrowseSort
{
    Title,
    Author,
    Newest,
    MostAvailable
}

public sealed record BookSummary(
    Guid TitleId,
    string Name,
    string Author,
    string Genre,
    string Format,
    string Isbn,
    int Year,
    string Description,
    int BorrowCount,
    Availability Availability);

public sealed record CopyLine(string Barcode, CopyCondition Condition, CopyStatus Status, DateOnly? DueOn);

public static class BrowseCatalog
{
    public const int NewArrivalFromYear = 2011;

    public static readonly string[] StaffPickNames =
    [
        "Noli Me Tangere",
        "Circe",
        "Sapiens",
        "Braiding Sweetgrass",
        "The Night Circus",
        "Clean Code",
        "Klara and the Sun",
        "The Housekeeper and the Professor"
    ];

    public static Availability AvailabilityFor(LibraryStore store, Guid titleId, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        var onHand = StockLedger.OnHand(store, titleId);
        var available = store.Copies.Count(copy => copy.TitleId == titleId && copy.Status == CopyStatus.Available);
        var onLoan = store.Copies.Count(copy => copy.TitleId == titleId && copy.Status == CopyStatus.OnLoan);
        var inRepair = store.Copies.Count(copy => copy.TitleId == titleId && copy.Status == CopyStatus.InRepair);
        DateOnly? nextDue = null;
        if (onLoan > 0)
        {
            var copyIds = store.Copies.Where(copy => copy.TitleId == titleId).Select(copy => copy.Id).ToHashSet();
            var dues = store.Loans.Where(loan => loan.IsOpen && copyIds.Contains(loan.CopyId)).Select(loan => loan.DueOn).ToList();
            if (dues.Count > 0)
                nextDue = dues.Min();
        }

        // A copy still out is part of on-hand. Ignore a stale due date when nothing is available to describe.
        if (available > 0)
            nextDue = null;

        return new Availability(onHand, available, onLoan, inRepair, nextDue);
    }

    public static IReadOnlyList<BookSummary> NewArrivals(LibraryStore store, DateOnly asOf) =>
        store.Titles
            .Where(title => title.Year >= NewArrivalFromYear)
            .OrderByDescending(title => title.Year)
            .ThenBy(title => title.Name, StringComparer.OrdinalIgnoreCase)
            .Select(title => Summarize(store, title, asOf))
            .ToList();

    public static IReadOnlyList<BookSummary> StaffPicks(LibraryStore store, DateOnly asOf)
    {
        var byName = store.Titles.ToDictionary(title => title.Name, StringComparer.OrdinalIgnoreCase);
        var picks = new List<BookSummary>();
        foreach (var name in StaffPickNames)
        {
            if (byName.TryGetValue(name, out var title))
                picks.Add(Summarize(store, title, asOf));
        }

        return picks;
    }

    public static IReadOnlyList<BookSummary> MostBorrowed(LibraryStore store, DateOnly asOf) =>
        store.Titles
            .Select(title => Summarize(store, title, asOf))
            .Where(book => book.BorrowCount > 0)
            .OrderByDescending(book => book.BorrowCount)
            .ThenBy(book => book.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static IReadOnlyList<BookSummary> ByGenre(LibraryStore store, string genre, DateOnly asOf) =>
        Search(store, asOf, null, genre, AvailabilityFilter.Any, BrowseSort.Title);

    public static IReadOnlyList<BookSummary> MoreByAuthor(LibraryStore store, Title title, DateOnly asOf) =>
        store.Titles
            .Where(other => other.Id != title.Id && other.Author.Equals(title.Author, StringComparison.OrdinalIgnoreCase))
            .OrderBy(other => other.Name, StringComparer.OrdinalIgnoreCase)
            .Select(other => Summarize(store, other, asOf))
            .ToList();

    public static IReadOnlyList<BookSummary> MoreInGenre(LibraryStore store, Title title, DateOnly asOf) =>
        store.Titles
            .Where(other => other.Id != title.Id && other.Genre.Equals(title.Genre, StringComparison.OrdinalIgnoreCase))
            .OrderBy(other => other.Name, StringComparer.OrdinalIgnoreCase)
            .Select(other => Summarize(store, other, asOf))
            .ToList();

    public static IReadOnlyList<CopyLine> Copies(LibraryStore store, Guid titleId) =>
        store.Copies
            .Where(copy => copy.TitleId == titleId)
            .OrderBy(copy => copy.Barcode, StringComparer.OrdinalIgnoreCase)
            .Select(copy =>
            {
                var loan = store.Loans.FirstOrDefault(item => item.CopyId == copy.Id && item.IsOpen);
                return new CopyLine(copy.Barcode, copy.Condition, copy.Status, loan?.DueOn);
            })
            .ToList();

    public static IReadOnlyList<BookSummary> Search(
        LibraryStore store,
        DateOnly asOf,
        string? term,
        string? genre,
        AvailabilityFilter availability,
        BrowseSort sort)
    {
        ArgumentNullException.ThrowIfNull(store);
        IEnumerable<Title> query = store.Titles;
        if (!string.IsNullOrWhiteSpace(genre))
            query = query.Where(title => title.Genre.Equals(genre.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(term))
        {
            var needle = term.Trim();
            var digits = CatalogService.IsbnDigits(needle);
            query = query.Where(title =>
                title.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                title.Author.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                title.Genre.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                title.Isbn.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                (digits.Length >= 4 && CatalogService.IsbnDigits(title.Isbn).Contains(digits, StringComparison.Ordinal)));
        }

        return Arrange(query.Select(title => Summarize(store, title, asOf)), availability, sort);
    }

    public static IReadOnlyList<BookSummary> Arrange(
        IEnumerable<BookSummary> books,
        AvailabilityFilter availability,
        BrowseSort sort)
    {
        var filtered = availability switch
        {
            AvailabilityFilter.Available => books.Where(book => book.Availability.Available > 0),
            AvailabilityFilter.OnLoan => books.Where(book => book.Availability.Available == 0 && book.Availability.OnLoan > 0),
            AvailabilityFilter.OutOfStock => books.Where(book => book.Availability.OnHand == 0),
            _ => books
        };

        return sort switch
        {
            BrowseSort.Author => filtered
                .OrderBy(book => book.Author, StringComparer.OrdinalIgnoreCase)
                .ThenBy(book => book.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            BrowseSort.Newest => filtered
                .OrderByDescending(book => book.Year)
                .ThenBy(book => book.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            BrowseSort.MostAvailable => filtered
                .OrderByDescending(book => book.Availability.Available)
                .ThenBy(book => book.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            _ => filtered
                .OrderBy(book => book.Name, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
    }

    public static bool IsNewArrival(Title title) => title.Year >= NewArrivalFromYear;

    public static bool IsMostBorrowed(LibraryStore store, Guid titleId)
    {
        ArgumentNullException.ThrowIfNull(store);
        var counts = store.Titles.ToDictionary(
            title => title.Id,
            title => store.Loans.Count(loan => store.Copies.Any(copy => copy.Id == loan.CopyId && copy.TitleId == title.Id)));
        if (!counts.TryGetValue(titleId, out var count) || count < 2)
            return false;
        return count == counts.Values.Max();
    }

    private static BookSummary Summarize(LibraryStore store, Title title, DateOnly asOf)
    {
        var borrowCount = store.Loans.Count(loan =>
            store.Copies.Any(copy => copy.Id == loan.CopyId && copy.TitleId == title.Id));
        return new BookSummary(
            title.Id,
            title.Name,
            title.Author,
            title.Genre,
            string.IsNullOrWhiteSpace(title.Format) ? "Paperback" : title.Format,
            title.Isbn,
            title.Year,
            title.Description,
            borrowCount,
            AvailabilityFor(store, title.Id, asOf));
    }
}
