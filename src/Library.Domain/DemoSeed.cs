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
        decimal UnitCost,
        string Format,
        string Description);

    private static readonly TitleSpec[] Catalog =
    [
        new("9780143039693", "Noli Me Tangere", "José Rizal", "Fiction", 1887, 4, 350m, "Paperback",
            "A young man returns to Manila and finds the town he left has not forgotten him."),
        new("9780141439518", "Pride and Prejudice", "Jane Austen", "Fiction", 1813, 2, 420m, "Paperback",
            "Two people talk past each other until the facts, and their pride, catch up."),
        new("9780743273565", "The Great Gatsby", "F. Scott Fitzgerald", "Fiction", 1925, 1, 399m, "Paperback",
            "A summer on Long Island, told by the neighbor who watched it unravel."),
        new("9780547928227", "The Hobbit", "J.R.R. Tolkien", "Fiction", 1937, 3, 550m, "Paperback",
            "A reluctant traveler is hired for a burglary and walks into a much longer road."),
        new("9780451524935", "1984", "George Orwell", "Fiction", 1949, 3, 399m, "Paperback",
            "A clerk in a watched city tries to keep one private thought."),
        new("9780385474542", "Things Fall Apart", "Chinua Achebe", "Fiction", 1958, 2, 420m, "Paperback",
            "A village wrestler meets a world that will not stay as he arranged it."),
        new("9780441172719", "Dune", "Frank Herbert", "Science Fiction", 1965, 3, 599m, "Hardcover",
            "A heir is dropped onto a desert planet where water, spice, and loyalty are the same fight."),
        new("9780060883287", "One Hundred Years of Solitude", "Gabriel García Márquez", "Fiction", 1967, 2, 520m, "Paperback",
            "A family repeats itself in a town that history refuses to leave alone."),
        new("9780553380163", "A Brief History of Time", "Stephen Hawking", "Science", 1988, 2, 650m, "Paperback",
            "Space, time, and the questions physics can pose without a wall of equations."),
        new("9780201616224", "The Pragmatic Programmer", "Andrew Hunt", "Technology", 1999, 2, 1900m, "Paperback",
            "Working habits for programmers who want the code, and the career, to last."),
        new("9780312427801", "The Housekeeper and the Professor", "Yoko Ogawa", "Fiction", 2003, 2, 510m, "Paperback",
            "A housekeeper, her son, and a mathematician whose memory lasts eighty minutes."),
        new("9780321125217", "Domain-Driven Design", "Eric Evans", "Technology", 2003, 2, 2200m, "Hardcover",
            "How to make software follow the language of the business instead of fighting it."),
        new("9781594631931", "The Kite Runner", "Khaled Hosseini", "Fiction", 2003, 3, 450m, "Paperback",
            "A friendship in Kabul, and the debt that follows one boy out of the country."),
        new("9780375842207", "The Book Thief", "Markus Zusak", "Fiction", 2005, 3, 499m, "Paperback",
            "A girl steals books in a German town while the narrator counts the cost."),
        new("9780132350884", "Clean Code", "Robert C. Martin", "Technology", 2008, 4, 1850m, "Paperback",
            "A practical argument for code that the next person can read without guessing."),
        new("9780062316097", "Sapiens", "Yuval Noah Harari", "History", 2011, 4, 799m, "Hardcover",
            "A long view of how a storytelling animal ended up running the planet."),
        new("9780374533557", "Thinking, Fast and Slow", "Daniel Kahneman", "Nonfiction", 2011, 3, 750m, "Paperback",
            "Two speeds of thinking, and the shortcuts that quietly steer a decision."),
        new("9780307744432", "The Night Circus", "Erin Morgenstern", "Fiction", 2011, 2, 560m, "Paperback",
            "A traveling circus that opens at dusk, and two magicians bound to a contest."),
        new("9780062060624", "The Song of Achilles", "Madeline Miller", "Fiction", 2011, 2, 599m, "Paperback",
            "The Iliad told from beside Achilles, by the friend who knew him first."),
        new("9781571313560", "Braiding Sweetgrass", "Robin Wall Kimmerer", "Science", 2013, 2, 920m, "Paperback",
            "A botanist braids indigenous knowledge and plant science into the same basket."),
        new("9780553418026", "The Martian", "Andy Weir", "Science Fiction", 2014, 2, 499m, "Paperback",
            "An astronaut stranded on Mars treats survival as a series of solvable problems."),
        new("9781476733500", "The Gene", "Siddhartha Mukherjee", "Science", 2016, 2, 890m, "Hardcover",
            "The history of the gene, from a garden in Brno to the clinic."),
        new("9781449373320", "Designing Data-Intensive Applications", "Martin Kleppmann", "Technology", 2017, 3, 2400m, "Hardcover",
            "How modern data systems store, move, and agree on a record."),
        new("9780316556347", "Circe", "Madeline Miller", "Fiction", 2018, 3, 599m, "Paperback",
            "The witch from the Odyssey, given the centuries the epic skipped."),
        new("9780735219090", "Where the Crawdads Sing", "Delia Owens", "Fiction", 2018, 3, 499m, "Paperback",
            "A girl raised by a marsh becomes the suspect in a death on the water."),
        new("9780735211292", "Atomic Habits", "James Clear", "Nonfiction", 2018, 4, 680m, "Paperback",
            "Small repeated changes, and why they beat a dramatic plan you abandon."),
        new("9781250107817", "Factfulness", "Hans Rosling", "Nonfiction", 2018, 2, 720m, "Paperback",
            "Ten instincts that make the world look worse than the numbers say it is."),
        new("9780525554912", "Patron Saints of Nothing", "Randy Ribay", "Fiction", 2019, 2, 520m, "Paperback",
            "A Filipino American teenager goes home to find out how his cousin died."),
        new("9780593135204", "Project Hail Mary", "Andy Weir", "Science Fiction", 2021, 4, 699m, "Hardcover",
            "A science teacher wakes up alone on a ship and has to remember the mission."),
        new("9780593318171", "Klara and the Sun", "Kazuo Ishiguro", "Science Fiction", 2021, 2, 640m, "Paperback",
            "An artificial friend watches the family she was bought to love.")
    ];

    public static LibraryStore Create(DateOnly today)
    {
        var store = new LibraryStore();
        var titles = new Dictionary<string, Title>(StringComparer.Ordinal);
        foreach (var spec in Catalog)
        {
            var title = CatalogService.AddTitle(
                store, spec.Isbn, spec.Name, spec.Author, spec.Genre, spec.Year, today, spec.Format, spec.Description);
            titles.Add(spec.Name, title);
        }

        var harbor = InventoryService.AddVendor(store, "Harbor Book Supply", "orders@harborbooks.example");
        var quill = InventoryService.AddVendor(store, "Quill Wholesale", "desk@quillwholesale.example");
        var aklat = InventoryService.AddVendor(store, "Aklat Trade Distributors", "sales@aklat.example");

        var opening = InventoryService.PlaceOrder(
            store,
            harbor.Id,
            today.AddDays(-120),
            Catalog.Select(spec => new OrderLine(titles[spec.Name].Id, spec.Copies, spec.UnitCost)).ToList());
        InventoryService.Receive(store, opening.Id, today.AddDays(-100), CopyCondition.New);

        InventoryService.Adjust(store, titles["Atomic Habits"].Id, -1, 0m,
            "Short shipment corrected after the opening count.", today.AddDays(-90), CopyCondition.New);
        InventoryService.Adjust(store, titles["Dune"].Id, 1, 599m,
            "Shelf reading found an unrecorded copy.", today.AddDays(-80), CopyCondition.Good);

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

        ReturnLoan(store, camille, titles["Sapiens"], today.AddDays(-80), today.AddDays(-70), ReturnDisposition.Good);
        ReturnLoan(store, liza, titles["Atomic Habits"], today.AddDays(-70), today.AddDays(-60), ReturnDisposition.Good);
        ReturnLoan(store, andrea, titles["The Hobbit"], today.AddDays(-65), today.AddDays(-55), ReturnDisposition.Good);
        ReturnLoan(store, paolo, titles["Where the Crawdads Sing"], today.AddDays(-75), today.AddDays(-65), ReturnDisposition.Good);
        ReturnLoan(store, maria, titles["The Kite Runner"], today.AddDays(-60), today.AddDays(-50), ReturnDisposition.Good);
        ReturnLoan(store, juan, titles["The Hobbit"], today.AddDays(-50), today.AddDays(-40), ReturnDisposition.Good);
        ReturnLoan(store, liza, titles["The Book Thief"], today.AddDays(-40), today.AddDays(-20), ReturnDisposition.Good);
        MemberAccounts.RecordPayment(store, liza.Id, 40m, today.AddDays(-18), "Cash at the desk");
        ReturnLoan(store, camille, titles["The Night Circus"], today.AddDays(-30), today.AddDays(-20), ReturnDisposition.Damaged);
        ReturnLoan(store, hiroshi, titles["Klara and the Sun"], today.AddDays(-25), today.AddDays(-10), ReturnDisposition.Lost);

        Issue(store, rafael, titles["Sapiens"], today.AddDays(-20));
        Issue(store, rafael, titles["Atomic Habits"], today.AddDays(-18));
        Issue(store, andrea, titles["Project Hail Mary"], today.AddDays(-16));

        var reprint = InventoryService.PlaceOrder(
            store,
            quill.Id,
            today.AddDays(-20),
            [
                new OrderLine(titles["Clean Code"].Id, 2, 1750m),
                new OrderLine(titles["Designing Data-Intensive Applications"].Id, 2, 2550m)
            ]);
        InventoryService.Receive(store, reprint.Id, today.AddDays(-12), CopyCondition.New);

        Issue(store, maria, titles["Clean Code"], today.AddDays(-10));
        Issue(store, paolo, titles["Circe"], today.AddDays(-5));
        Issue(store, maria, titles["Noli Me Tangere"], today.AddDays(-2));
        Issue(store, juan, titles["The Great Gatsby"], today.AddDays(-1));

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
        MemberService.Register(store, name, tier, today.AddDays(joinedDays), today.AddDays(expiresDays), today);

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
