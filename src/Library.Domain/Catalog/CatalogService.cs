namespace Library.Domain;

public static class CatalogService
{
    public static Title AddTitle(
        LibraryStore store,
        string isbn,
        string name,
        string author,
        string genre,
        int year,
        DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(author))
            throw new DomainException("Author is required.");
        if (string.IsNullOrWhiteSpace(genre))
            throw new DomainException("Genre is required.");
        if (string.IsNullOrWhiteSpace(isbn))
            throw new DomainException("ISBN is required.");
        if (year < 1450 || year > asOf.Year + 1)
            throw new DomainException("Publication year is out of range.");

        var normalized = NormalizeIsbn(isbn);
        if (normalized.Length < 10)
            throw new DomainException("ISBN must be at least 10 characters.");
        if (store.Titles.Any(title => NormalizeIsbn(title.Isbn) == normalized))
            throw new DomainException("A title with this ISBN is already in the catalog.");

        var added = new Title
        {
            Id = Guid.NewGuid(),
            Isbn = isbn.Trim(),
            Name = name.Trim(),
            Author = author.Trim(),
            Genre = genre.Trim(),
            Year = year
        };
        store.Titles.Add(added);
        return added;
    }

    public static string NormalizeIsbn(string isbn) =>
        new string(isbn.Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();

    internal static Title Require(LibraryStore store, Guid titleId) =>
        store.Titles.SingleOrDefault(title => title.Id == titleId)
        ?? throw new DomainException("Title not found.");
}
