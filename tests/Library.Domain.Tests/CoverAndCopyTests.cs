namespace Library.Domain.Tests;

public class CoverAndCopyTests
{
    [Theory]
    [InlineData(0, "0 titles")]
    [InlineData(1, "1 title")]
    [InlineData(2, "2 titles")]
    [InlineData(30, "30 titles")]
    public void TitleCount_UsesSingularOnlyForOne(int count, string expected)
    {
        Assert.Equal(expected, CatalogText.TitleCount(count));
    }

    [Fact]
    public void CoverCatalog_SendsPachinkoToAnEditionWithACover()
    {
        Assert.Equal("9781455563937", CoverCatalog.CoverIsbn("9781455563930"));
        Assert.Equal(
            "https://covers.openlibrary.org/b/isbn/9781455563937-M.jpg?default=false",
            CoverCatalog.CoverUrl("9781455563930"));
    }

    [Fact]
    public void CoverCatalog_LeavesOtherTitlesOnTheirOwnIsbn()
    {
        Assert.Equal("9780062316097", CoverCatalog.CoverIsbn("9780062316097"));
        Assert.Contains("9780062316097", CoverCatalog.CoverUrl("978-0-06-231609-7"));
    }
}
