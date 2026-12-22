namespace Library.Domain.Tests;

public class CatalogExportTests
{
    private static readonly DateOnly Today = new(2026, 12, 8);

    [Theory]
    [InlineData("9780593318171")]
    [InlineData("978-0-593-31817-1")]
    [InlineData("978 0 593 31817 1")]
    [InlineData("9780593318")]
    public void Search_FindsKlaraByIsbn13(string query)
    {
        var store = DemoSeed.Create(Today);
        var hits = BrowseCatalog.Search(store, Today, query, null, AvailabilityFilter.Any, BrowseSort.Title);
        Assert.Contains(hits, book => book.Name == "Klara and the Sun");
        Assert.Single(hits);
    }

    [Fact]
    public void Search_FindsKlaraByIsbn10WithOrWithoutHyphens()
    {
        var isbn10 = IsbnMatch.ToIsbn10("9780593318171");
        Assert.False(string.IsNullOrEmpty(isbn10));
        var hyphenated = $"{isbn10![..1]}-{isbn10[1..4]}-{isbn10[4..9]}-{isbn10[9]}";

        var store = DemoSeed.Create(Today);
        foreach (var query in new[] { isbn10, hyphenated })
        {
            var hits = BrowseCatalog.Search(store, Today, query, null, AvailabilityFilter.Any, BrowseSort.Title);
            Assert.Contains(hits, book => book.Name == "Klara and the Sun");
        }
    }

    [Fact]
    public void Search_StillFindsTheTitle1984()
    {
        var store = DemoSeed.Create(Today);
        var hits = BrowseCatalog.Search(store, Today, "1984", null, AvailabilityFilter.Any, BrowseSort.Title);
        Assert.Contains(hits, book => book.Name == "1984");
    }

    [Fact]
    public void Isbn10_RoundTripsAKnownIsbn13()
    {
        Assert.Equal("0306406152", IsbnMatch.ToIsbn10("9780306406157"));
        Assert.True(IsbnMatch.TryIsbn10To13("0-306-40615-2".Replace("-", ""), out var isbn13));
        Assert.Equal("9780306406157", isbn13);
        Assert.True(IsbnMatch.Matches("9780306406157", "0306406152"));
    }

    [Fact]
    public void Csv_EscapesCommasQuotesAndNewlines()
    {
        Assert.Equal("Plain", CatalogCsv.Escape("Plain"));
        Assert.Equal("\"Lee, Min\"", CatalogCsv.Escape("Lee, Min"));
        Assert.Equal("\"She said \"\"hello\"\"\"", CatalogCsv.Escape("She said \"hello\""));
        Assert.Equal("\"two\nlines\"", CatalogCsv.Escape("two\nlines"));
    }

    [Fact]
    public void Csv_WritesHeadersAndOneRowPerBook()
    {
        var store = DemoSeed.Create(Today);
        var books = BrowseCatalog.Search(store, Today, "Clean", null, AvailabilityFilter.Any, BrowseSort.Title);
        var csv = CatalogCsv.Build(books);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(CatalogCsv.Header, lines[0]);
        Assert.Equal(books.Count + 1, lines.Length);
        Assert.Contains("Clean Code", csv);
        Assert.StartsWith("Title,Author,ISBN,Category,Format,Available,Total,Status", csv);
    }

    [Fact]
    public void LedgerInsights_OnHandIsTheSumOfQuantities()
    {
        var store = DemoSeed.Create(Today);
        var summed = store.Titles.Sum(title => StockLedger.OnHand(store, title.Id));
        Assert.Equal(summed, LedgerInsights.OnHand(store));
        Assert.Equal(store.Ledger.Sum(entry => entry.Quantity), LedgerInsights.OnHand(store));
        Assert.Equal(store.Ledger.Count, LedgerInsights.NewestFirst(store).Count);
        Assert.True(LedgerInsights.NewestFirst(store)[0].Sequence >= LedgerInsights.NewestFirst(store)[^1].Sequence);
    }
}
