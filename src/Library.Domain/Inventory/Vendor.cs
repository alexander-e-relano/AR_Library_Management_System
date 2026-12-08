namespace Library.Domain;

public sealed class Vendor
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Contact { get; set; } = "";
}
