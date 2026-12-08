using Library.Domain;

namespace Library.Web;

public sealed record HeroSlide(string Heading, string Blurb, string Href, IReadOnlyList<BookSummary> Books);
