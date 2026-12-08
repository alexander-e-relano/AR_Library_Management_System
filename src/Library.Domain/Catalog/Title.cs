namespace Library.Domain;

public sealed class Title
{
    public Guid Id { get; set; }
    public string Isbn { get; set; } = "";
    public string Name { get; set; } = "";
    public string Author { get; set; } = "";
    public string Genre { get; set; } = "";
    public int Year { get; set; }
    public string Format { get; set; } = "Paperback";
    public string Description { get; set; } = "";
    public string Publisher { get; set; } = "";
    public int Pages { get; set; }
    public string Language { get; set; } = "English";
    public string CallNumber { get; set; } = "";
}
