namespace Library.Domain;

public static class DemoSeed
{
    private readonly record struct TitleSpec(
        string Isbn,
        string Name,
        string Author,
        string Genre,
        int Year,
        int Copies,
        decimal UnitCost);

    private static readonly TitleSpec[] Catalog =
    [
        new("978-971-27-2584-3", "Noli Me Tangere", "José Rizal", "Fiction", 1887, 4, 350m),
        new("978-971-27-2585-0", "El Filibusterismo", "José Rizal", "Fiction", 1891, 3, 350m),
        new("978-971-27-1001-3", "Dekada '70", "Lualhati Bautista", "Fiction", 1983, 3, 320m),
        new("978-971-27-1002-0", "Bata, Bata... Pa'no Ka Ginawa?", "Lualhati Bautista", "Fiction", 1988, 2, 320m),
        new("978-029-59-5897-6", "America Is in the Heart", "Carlos Bulosan", "Fiction", 1946, 2, 450m),
        new("978-037-41-7478-8", "Ilustrado", "Miguel Syjuco", "Fiction", 2008, 3, 499m),
        new("978-161-69-5946-3", "Insurrecto", "Gina Apostol", "Fiction", 2018, 2, 550m),
        new("978-164-60-5010-8", "Smaller and Smaller Circles", "F.H. Batacan", "Mystery", 2002, 2, 420m),
        new("978-971-27-0420-3", "The Woman Who Had Two Navels", "Nick Joaquin", "Fiction", 1961, 2, 380m),
        new("978-971-27-0501-9", "Po-on", "F. Sionil José", "Fiction", 1984, 2, 390m),
        new("978-039-33-4215-6", "Gun Dealers' Daughter", "Gina Apostol", "Fiction", 2010, 2, 480m),
        new("978-052-55-5491-2", "Patron Saints of Nothing", "Randy Ribay", "Fiction", 2019, 2, 520m),
        new("978-013-23-5088-4", "Clean Code", "Robert C. Martin", "Technology", 2008, 4, 1850m),
        new("978-144-93-7332-0", "Designing Data-Intensive Applications", "Martin Kleppmann", "Technology", 2017, 3, 2400m),
        new("978-032-11-2521-7", "Domain-Driven Design", "Eric Evans", "Technology", 2003, 2, 2200m),
        new("978-013-59-5705-9", "The Pragmatic Programmer", "Andrew Hunt", "Technology", 1999, 2, 1900m),
        new("978-055-33-8016-3", "A Brief History of Time", "Stephen Hawking", "Science", 1988, 2, 650m),
        new("978-006-23-1609-7", "Sapiens", "Yuval Noah Harari", "History", 2011, 4, 799m),
        new("978-147-67-3350-0", "The Gene", "Siddhartha Mukherjee", "Science", 2016, 2, 890m),
        new("978-157-13-1356-0", "Braiding Sweetgrass", "Robin Wall Kimmerer", "Science", 2013, 2, 920m),
        new("978-067-94-4432-9", "The Warmth of Other Suns", "Isabel Wilkerson", "History", 2010, 2, 980m),
        new("978-037-45-3355-7", "Thinking, Fast and Slow", "Daniel Kahneman", "Nonfiction", 2011, 3, 750m),
        new("978-039-95-9050-4", "Educated", "Tara Westover", "Biography", 2018, 2, 680m),
        new("978-031-65-5634-7", "Circe", "Madeline Miller", "Fiction", 2018, 3, 599m),
        new("978-030-77-4443-2", "The Night Circus", "Erin Morgenstern", "Fiction", 2011, 2, 560m),
        new("978-059-31-3520-4", "Project Hail Mary", "Andy Weir", "Science Fiction", 2021, 4, 699m),
        new("978-059-33-1817-1", "Klara and the Sun", "Kazuo Ishiguro", "Fiction", 2021, 2, 640m),
        new("978-145-55-6393-0", "Pachinko", "Min Jin Lee", "Fiction", 2017, 3, 720m),
        new("978-031-24-2780-1", "The Housekeeper and the Professor", "Yoko Ogawa", "Fiction", 2003, 2, 510m),
        new("978-073-52-1129-2", "Atomic Habits", "James Clear", "Nonfiction", 2018, 4, 680m)
    ];

    public static LibraryStore Create(DateOnly today)
    {
        var store = new LibraryStore();
        var titles = new Dictionary<string, Title>(StringComparer.Ordinal);
        foreach (var spec in Catalog)
        {
            var title = CatalogService.AddTitle(store, spec.Isbn, spec.Name, spec.Author, spec.Genre, spec.Year, today);
            titles.Add(spec.Name, title);
        }

        var national = InventoryService.AddVendor(store, "National Book Store", "orders@nbs.example");
        var fullyBooked = InventoryService.AddVendor(store, "Fully Booked", "desk@fullybooked.example");
        var aklat = InventoryService.AddVendor(store, "Aklat Trade Distributors", "sales@aklat.example");

        var opening = InventoryService.PlaceOrder(
            store,
            national.Id,
            today.AddDays(-120),
            Catalog.Select(spec => new OrderLine(titles[spec.Name].Id, spec.Copies, spec.UnitCost)).ToList());
        InventoryService.Receive(store, opening.Id, today.AddDays(-100), CopyCondition.New);

        InventoryService.Adjust(
            store,
            titles["Atomic Habits"].Id,
            -1,
            0m,
            "Short shipment corrected after the opening count.",
            today.AddDays(-90),
            CopyCondition.New);
        InventoryService.Adjust(
            store,
            titles["Po-on"].Id,
            1,
            390m,
            "Shelf reading found an unrecorded copy.",
            today.AddDays(-80),
            CopyCondition.Good);

        var maria = Member(store, "Maria Santos", MembershipTier.Standard, today, -800, 365);
        var juan = Member(store, "Juan dela Cruz", MembershipTier.Student, today, -200, 180);
        var andrea = Member(store, "Andrea Lim", MembershipTier.Staff, today, -1500, 365);
        var paolo = Member(store, "Paolo Reyes", MembershipTier.Standard, today, -400, 200);
        var camille = Member(store, "Camille Garcia", MembershipTier.Student, today, -100, 90);
        var hiroshi = Member(store, "Hiroshi Tan", MembershipTier.Standard, today, -600, 300);
        Member(store, "Bea Navarro", MembershipTier.Student, today, -500, -20);
        var rafael = Member(store, "Rafael Cruz", MembershipTier.Standard, today, -300, 100);
        var liza = Member(store, "Liza Mendoza", MembershipTier.Staff, today, -1200, 365);
        Member(store, "Omar Villanueva", MembershipTier.Standard, today, -700, -5);

        ReturnLoan(store, maria, titles["Pachinko"], today.AddDays(-60), today.AddDays(-50), ReturnDisposition.Good);
        ReturnLoan(store, juan, titles["Educated"], today.AddDays(-50), today.AddDays(-40), ReturnDisposition.Good);
        ReturnLoan(store, liza, titles["Dekada '70"], today.AddDays(-40), today.AddDays(-20), ReturnDisposition.Good);
        MemberAccounts.RecordPayment(store, liza.Id, 40m, today.AddDays(-18), "Cash at the desk");
        ReturnLoan(store, camille, titles["The Night Circus"], today.AddDays(-30), today.AddDays(-20), ReturnDisposition.Damaged);
        ReturnLoan(store, hiroshi, titles["Klara and the Sun"], today.AddDays(-25), today.AddDays(-10), ReturnDisposition.Lost);

        Issue(store, rafael, titles["Sapiens"], today.AddDays(-20));
        Issue(store, rafael, titles["Atomic Habits"], today.AddDays(-18));
        Issue(store, andrea, titles["Project Hail Mary"], today.AddDays(-16));

        var reprint = InventoryService.PlaceOrder(
            store,
            fullyBooked.Id,
            today.AddDays(-20),
            [
                new OrderLine(titles["Clean Code"].Id, 2, 1750m),
                new OrderLine(titles["Designing Data-Intensive Applications"].Id, 2, 2550m)
            ]);
        InventoryService.Receive(store, reprint.Id, today.AddDays(-12), CopyCondition.New);

        Issue(store, maria, titles["Clean Code"], today.AddDays(-10));
        Issue(store, paolo, titles["Circe"], today.AddDays(-5));
        Issue(store, maria, titles["Noli Me Tangere"], today.AddDays(-2));
        Issue(store, juan, titles["Ilustrado"], today.AddDays(-1));

        InventoryService.PlaceOrder(
            store,
            aklat.Id,
            today.AddDays(-3),
            [
                new OrderLine(titles["Noli Me Tangere"].Id, 2, 360m),
                new OrderLine(titles["Patron Saints of Nothing"].Id, 2, 530m)
            ]);

        return store;
    }

    private static Member Member(
        LibraryStore store,
        string name,
        MembershipTier tier,
        DateOnly today,
        int joinedDays,
        int expiresDays) =>
        MemberService.Register(
            store,
            name,
            tier,
            today.AddDays(joinedDays),
            today.AddDays(expiresDays),
            today);

    private static Loan Issue(LibraryStore store, Member member, Title title, DateOnly asOf)
    {
        var copy = store.Copies.First(item => item.TitleId == title.Id && item.Status == CopyStatus.Available);
        return CirculationService.Issue(store, member.Id, copy.Barcode, asOf);
    }

    private static void ReturnLoan(
        LibraryStore store,
        Member member,
        Title title,
        DateOnly issuedOn,
        DateOnly returnedOn,
        ReturnDisposition disposition)
    {
        var loan = Issue(store, member, title, issuedOn);
        CirculationService.Return(store, loan.Id, disposition, returnedOn);
    }
}
