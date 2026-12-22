namespace Library.Domain;

/// <summary>Matches ISBN-10 and ISBN-13 queries, with or without hyphens, including prefixes.</summary>
public static class IsbnMatch
{
    public static bool Matches(string storedIsbn, string? query)
    {
        if (!TryIsbnQuery(query, out var needle))
            return false;

        var isbn13 = CatalogService.IsbnDigits(storedIsbn);
        if (isbn13.Length == 0)
            return false;

        if (isbn13.Contains(needle, StringComparison.Ordinal))
            return true;

        var isbn10 = ToIsbn10(isbn13);
        if (isbn10 is not null && isbn10.Contains(needle, StringComparison.Ordinal))
            return true;

        if (needle.Length == 10 && TryIsbn10To13(needle, out var converted))
            return isbn13 == converted;

        return false;
    }

    public static bool TryIsbnQuery(string? query, out string needle)
    {
        needle = "";
        if (string.IsNullOrWhiteSpace(query))
            return false;

        var compact = new string(query.Where(ch => !char.IsWhiteSpace(ch) && ch != '-').ToArray()).ToUpperInvariant();
        if (compact.Length < 3)
            return false;
        if (compact.Any(ch => !char.IsDigit(ch) && ch != 'X'))
            return false;
        if (compact.Contains('X') && compact[^1] != 'X')
            return false;
        if (compact.Count(ch => ch == 'X') > 1)
            return false;

        needle = compact;
        return true;
    }

    public static string? ToIsbn10(string isbn13)
    {
        var digits = CatalogService.IsbnDigits(isbn13);
        if (digits.Length != 13 || !digits.StartsWith("978", StringComparison.Ordinal))
            return null;

        var body = digits.Substring(3, 9);
        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += (body[i] - '0') * (10 - i);
        var check = (11 - (sum % 11)) % 11;
        return body + (check == 10 ? "X" : check.ToString());
    }

    public static bool TryIsbn10To13(string isbn10, out string isbn13)
    {
        isbn13 = "";
        var compact = isbn10.Trim().ToUpperInvariant();
        if (compact.Length != 10)
            return false;
        if (compact.Take(9).Any(ch => !char.IsDigit(ch)))
            return false;
        if (!char.IsDigit(compact[9]) && compact[9] != 'X')
            return false;

        var body = "978" + compact[..9];
        var sum = 0;
        for (var i = 0; i < 12; i++)
            sum += (body[i] - '0') * (i % 2 == 0 ? 1 : 3);
        var check = (10 - (sum % 10)) % 10;
        isbn13 = body + check.ToString();
        return true;
    }
}
