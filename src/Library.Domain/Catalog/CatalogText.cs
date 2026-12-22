namespace Library.Domain;

public static class CatalogText
{
    public static string TitleCount(int count) =>
        count == 1 ? "1 title" : $"{count} titles";
}
