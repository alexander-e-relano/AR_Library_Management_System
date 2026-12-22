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
        Assert.Equal("9781455563930", CoverCatalog.CoverIsbn("9781455563930"));
        Assert.Equal("9781455563937", CoverCatalog.PachinkoCoverSourceIsbn);
        Assert.Equal("images/covers/9781455563930.webp", CoverCatalog.CoverUrl("9781455563930"));
    }

    [Fact]
    public void CoverCatalog_LeavesOtherTitlesOnTheirOwnIsbn()
    {
        Assert.Equal("9780062316097", CoverCatalog.CoverIsbn("9780062316097"));
        Assert.Equal("images/covers/9780062316097.webp", CoverCatalog.CoverUrl("978-0-06-231609-7"));
    }

    [Fact]
    public void CoverCatalog_HasALocalWebpForEverySeededTitle()
    {
        var covers = Path.Combine(RepoRoot(), "src", "Library.Web", "wwwroot", "images", "covers");
        var store = DemoSeed.Create(new DateOnly(2026, 12, 8));
        Assert.Equal(30, store.Titles.Count);
        foreach (var title in store.Titles)
        {
            var path = Path.Combine(covers, CoverCatalog.FileName(title.Isbn));
            Assert.True(File.Exists(path), title.Name);
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 1500, title.Name);
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal("WEBP", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AR_Library_Management_System.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
