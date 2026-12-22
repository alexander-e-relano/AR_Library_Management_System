using System.Text;

namespace Library.Domain;

public static class CatalogCsv
{
    public const string FileName = "ar-library-catalog.csv";
    public const string Header = "Title,Author,ISBN,Category,Format,Available,Total,Status";

    public static string Build(IEnumerable<BookSummary> books)
    {
        ArgumentNullException.ThrowIfNull(books);
        var text = new StringBuilder();
        text.Append(Header).Append("\r\n");
        foreach (var book in books)
        {
            text.Append(Escape(book.Name)).Append(',');
            text.Append(Escape(book.Author)).Append(',');
            text.Append(Escape(book.Isbn)).Append(',');
            text.Append(Escape(book.Genre)).Append(',');
            text.Append(Escape(book.Format)).Append(',');
            text.Append(book.Availability.Available).Append(',');
            text.Append(book.Availability.OnHand).Append(',');
            text.Append(Escape(book.Availability.Label)).Append("\r\n");
        }

        return text.ToString();
    }

    public static string Escape(string? value)
    {
        var text = value ?? "";
        if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }
}
