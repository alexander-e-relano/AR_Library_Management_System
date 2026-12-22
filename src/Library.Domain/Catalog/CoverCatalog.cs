namespace Library.Domain;

/// <summary>
/// Open Library cover lookup. A catalog ISBN stays on the title even when that
/// edition has no cover; the cover request uses an edition that does.
/// </summary>
public static class CoverCatalog
{
    // Pachinko paperback 9781455563930 returns 404 from covers.openlibrary.org.
    // 9781455563937 is the same work and returns a real cover.
    private static readonly Dictionary<string, string> CoverIsbnByCatalogIsbn = new(StringComparer.Ordinal)
    {
        ["9781455563930"] = "9781455563937"
    };

    public static string CoverIsbn(string isbn)
    {
        var digits = CatalogService.IsbnDigits(isbn);
        return CoverIsbnByCatalogIsbn.TryGetValue(digits, out var cover) ? cover : digits;
    }

    public static string? CoverUrl(string isbn)
    {
        var digits = CoverIsbn(isbn);
        return digits.Length >= 10
            ? $"https://covers.openlibrary.org/b/isbn/{digits}-M.jpg?default=false"
            : null;
    }
}
