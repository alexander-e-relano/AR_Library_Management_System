namespace Library.Domain;

public sealed record OverdueRow(
    Guid LoanId,
    Guid MemberId,
    string MemberName,
    string Title,
    string Barcode,
    DateOnly IssuedOn,
    DateOnly DueOn,
    int DaysLate,
    decimal ProjectedFine);

public sealed record LoanView(
    Guid LoanId,
    Guid MemberId,
    string MemberName,
    string Title,
    string Barcode,
    CopyStatus CopyStatus,
    DateOnly IssuedOn,
    DateOnly DueOn,
    DateOnly? ReturnedOn,
    ReturnDisposition? Disposition,
    int DaysLate,
    decimal ProjectedFine,
    bool Open);

public sealed record MemberRow(
    Guid Id,
    string Name,
    MembershipTier Tier,
    MemberStatus Status,
    DateOnly ExpiresOn,
    int OpenLoans,
    decimal Balance,
    bool CanBorrow);

public sealed record TitleStock(
    Guid TitleId,
    string Name,
    string Author,
    string Genre,
    int OnHand,
    int Available,
    int OnLoan,
    decimal AverageCost,
    decimal Value);

public sealed record MovementRow(
    int Sequence,
    DateOnly OccurredOn,
    string Title,
    LedgerEntryType Type,
    int Quantity,
    decimal UnitCost,
    int OnHandAfter,
    string Note);

public static class LibraryQueries
{
    public static int TitleCount(LibraryStore store) => store.Titles.Count;

    public static int CopiesOnHand(LibraryStore store) =>
        store.Titles.Sum(title => StockLedger.OnHand(store, title.Id));

    public static int CopiesOnLoan(LibraryStore store) =>
        store.Loans.Count(loan => loan.IsOpen);

    public static IReadOnlyList<OverdueRow> Overdue(LibraryStore store, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.Loans
            .Where(loan => loan.IsOpen && asOf > loan.DueOn)
            .Select(loan =>
            {
                var copy = CopyOf(store, loan);
                var title = CatalogService.Require(store, copy.TitleId);
                var member = MemberService.Require(store, loan.MemberId);
                var days = FineCalculator.DaysLate(loan.DueOn, asOf);
                return new OverdueRow(
                    loan.Id,
                    member.Id,
                    member.Name,
                    title.Name,
                    copy.Barcode,
                    loan.IssuedOn,
                    loan.DueOn,
                    days,
                    FineCalculator.OverdueFine(loan.DueOn, asOf, store.Policy.DailyFineRate));
            })
            .OrderByDescending(row => row.DaysLate)
            .ThenBy(row => row.MemberName)
            .ToList();
    }

    public static IReadOnlyList<LoanView> Loans(LibraryStore store, DateOnly asOf, Guid? memberId = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        IEnumerable<Loan> loans = store.Loans;
        if (memberId is Guid id)
            loans = loans.Where(loan => loan.MemberId == id);

        return loans
            .Select(loan =>
            {
                var copy = CopyOf(store, loan);
                var title = CatalogService.Require(store, copy.TitleId);
                var member = MemberService.Require(store, loan.MemberId);
                var settledOn = loan.ReturnedOn ?? asOf;
                return new LoanView(
                    loan.Id,
                    member.Id,
                    member.Name,
                    title.Name,
                    copy.Barcode,
                    copy.Status,
                    loan.IssuedOn,
                    loan.DueOn,
                    loan.ReturnedOn,
                    loan.Disposition,
                    FineCalculator.DaysLate(loan.DueOn, settledOn),
                    loan.IsOpen ? FineCalculator.OverdueFine(loan.DueOn, asOf, store.Policy.DailyFineRate) : 0m,
                    loan.IsOpen);
            })
            .OrderByDescending(view => view.Open)
            .ThenBy(view => view.DueOn)
            .ThenBy(view => view.MemberName)
            .ToList();
    }

    public static IReadOnlyList<MemberRow> Members(LibraryStore store, DateOnly asOf, string? term, MemberStatus? status, MembershipTier? tier)
    {
        ArgumentNullException.ThrowIfNull(store);
        IEnumerable<Member> members = store.Members;
        if (status is MemberStatus selectedStatus)
            members = members.Where(member => member.Status == selectedStatus);
        if (tier is MembershipTier selectedTier)
            members = members.Where(member => member.Tier == selectedTier);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var needle = term.Trim();
            members = members.Where(member => member.Name.Contains(needle, StringComparison.OrdinalIgnoreCase));
        }

        return members
            .OrderBy(member => member.Name, StringComparer.OrdinalIgnoreCase)
            .Select(member => new MemberRow(
                member.Id,
                member.Name,
                member.Tier,
                member.Status,
                member.ExpiresOn,
                store.Loans.Count(loan => loan.MemberId == member.Id && loan.IsOpen),
                MemberAccounts.Balance(store, member.Id),
                member.CanBorrow(asOf)))
            .ToList();
    }

    public static IEnumerable<Title> SearchTitles(LibraryStore store, string? term, string? genre)
    {
        ArgumentNullException.ThrowIfNull(store);
        IEnumerable<Title> query = store.Titles;
        if (!string.IsNullOrWhiteSpace(genre))
            query = query.Where(title => title.Genre.Equals(genre, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(term))
        {
            var needle = term.Trim();
            query = query.Where(title =>
                title.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                title.Author.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                title.Isbn.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                title.Genre.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                IsbnMatch.Matches(title.Isbn, needle));
        }

        return query.OrderBy(title => title.Name, StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> Genres(LibraryStore store) =>
        store.Titles
            .Select(title => title.Genre)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(genre => genre, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static IReadOnlyList<TitleStock> StockByTitle(LibraryStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.Titles
            .OrderBy(title => title.Name, StringComparer.OrdinalIgnoreCase)
            .Select(title =>
            {
                var position = StockLedger.Position(store.Ledger.Where(entry => entry.TitleId == title.Id));
                var copies = store.Copies.Where(copy => copy.TitleId == title.Id).ToList();
                return new TitleStock(
                    title.Id,
                    title.Name,
                    title.Author,
                    title.Genre,
                    position.OnHand,
                    copies.Count(copy => copy.Status == CopyStatus.Available),
                    copies.Count(copy => copy.Status == CopyStatus.OnLoan),
                    position.AverageCost,
                    position.Value);
            })
            .ToList();
    }

    public static IReadOnlyList<MovementRow> Movements(LibraryStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        var rows = new List<MovementRow>();
        foreach (var group in store.Ledger.GroupBy(entry => entry.TitleId))
        {
            var title = CatalogService.Require(store, group.Key);
            var running = 0;
            foreach (var entry in group.OrderBy(entry => entry.Sequence))
            {
                running += entry.Quantity;
                rows.Add(new MovementRow(
                    entry.Sequence,
                    entry.OccurredOn,
                    title.Name,
                    entry.Type,
                    entry.Quantity,
                    entry.UnitCost,
                    running,
                    entry.Note));
            }
        }

        return rows.OrderByDescending(row => row.Sequence).ToList();
    }

    public static int AvailableCopies(LibraryStore store, Guid titleId) =>
        store.Copies.Count(copy => copy.TitleId == titleId && copy.Status == CopyStatus.Available);

    public static int OnLoanCopies(LibraryStore store, Guid titleId) =>
        store.Copies.Count(copy => copy.TitleId == titleId && copy.Status == CopyStatus.OnLoan);

    private static Copy CopyOf(LibraryStore store, Loan loan) =>
        store.Copies.SingleOrDefault(copy => copy.Id == loan.CopyId)
        ?? throw new DomainException("Copy not found.");
}
