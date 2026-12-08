namespace Library.Domain.Tests;

internal static class Desk
{
    public static readonly DateOnly Today = new(2026, 6, 15);

    public static (LibraryStore Store, Member Member, Title Title, Copy Copy) Single(int copies = 1, decimal unitCost = 100m)
    {
        var store = new LibraryStore();
        var title = CatalogService.AddTitle(store, "9780132350884", "Clean Code", "Robert C. Martin", "Technology", 2008, Today);
        var vendor = InventoryService.AddVendor(store, "National Book Store", "orders@example.com");
        var order = InventoryService.PlaceOrder(store, vendor.Id, Today.AddDays(-10), [new OrderLine(title.Id, copies, unitCost)]);
        var created = InventoryService.Receive(store, order.Id, Today.AddDays(-9), CopyCondition.New);
        var member = MemberService.Register(store, "Maria Santos", MembershipTier.Standard, Today.AddYears(-1), Today.AddYears(1), Today);
        return (store, member, title, created[0]);
    }

    public static LibraryStore Many(int titles, int copiesEach, out Member member, out List<Copy> copies)
    {
        var store = new LibraryStore();
        var vendor = InventoryService.AddVendor(store, "Vendor", "desk@example.com");
        var lines = new List<OrderLine>();
        for (var i = 0; i < titles; i++)
        {
            var title = CatalogService.AddTitle(store, $"978000000{i:0000}", $"Title {i}", "Author", "Fiction", 2020, Today);
            lines.Add(new OrderLine(title.Id, copiesEach, 50m + i));
        }

        var order = InventoryService.PlaceOrder(store, vendor.Id, Today.AddDays(-5), lines);
        copies = InventoryService.Receive(store, order.Id, Today.AddDays(-4), CopyCondition.Good).ToList();
        member = MemberService.Register(store, "Juan dela Cruz", MembershipTier.Student, Today.AddYears(-1), Today.AddYears(1), Today);
        return store;
    }

    public static void AssertStockMatchesCopies(LibraryStore store)
    {
        foreach (var title in store.Titles)
        {
            var onHand = StockLedger.OnHand(store, title.Id);
            var physical = store.Copies.Count(copy => copy.TitleId == title.Id && copy.Status is CopyStatus.Available or CopyStatus.OnLoan);
            Assert.Equal(physical, onHand);
            Assert.Equal(onHand, StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id)).OnHand);
        }
    }
}
