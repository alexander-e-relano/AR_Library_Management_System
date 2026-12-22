namespace Library.Domain;

/// <summary>
/// Local cover files under wwwroot/images/covers, keyed by the catalog ISBN.
/// Pachinko's paperback ISBN has no Open Library image, so that file was made
/// from edition 9781455563937.
/// </summary>
public static class CoverCatalog
{
    public const string PachinkoCatalogIsbn = "9781455563930";
    public const string PachinkoCoverSourceIsbn = "9781455563937";

    public static string CoverIsbn(string isbn) => CatalogService.IsbnDigits(isbn);

    public static string FileName(string isbn) => CoverIsbn(isbn) + ".webp";

    public static string? CoverUrl(string isbn)
    {
        var digits = CoverIsbn(isbn);
        return digits.Length >= 10 ? $"images/covers/{digits}.webp" : null;
    }
}
