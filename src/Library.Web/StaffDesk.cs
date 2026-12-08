using Library.Domain;

namespace Library.Web;

public sealed record FeedItem(DateOnly Day, int Rank, string Kind, string Text);

public static class StaffDesk
{
    public static int InRepair(LibraryStore store) =>
        store.Copies.Count(copy => copy.Status == CopyStatus.InRepair);

    public static int OpenRepairs(LibraryStore store) =>
        store.Repairs.Count(order => order.IsOpen);

    public static decimal OutstandingFines(LibraryStore store) =>
        store.Members.Sum(member =>
        {
            var balance = MemberAccounts.Balance(store, member.Id);
            return balance > 0 ? balance : 0m;
        });

    public static IReadOnlyList<FeedItem> Feed(LibraryStore store)
    {
        var items = new List<FeedItem>();
        foreach (var entry in store.Ledger)
        {
            var title = store.Titles.SingleOrDefault(item => item.Id == entry.TitleId)?.Name ?? "Title";
            items.Add(new FeedItem(entry.OccurredOn, entry.Sequence, "Ledger",
                $"{TextFormat.LedgerType(entry.Type)} {TextFormat.SignedQty(entry.Quantity)} · {title}"));
        }

        foreach (var loan in store.Loans)
        {
            var copy = store.Copies.SingleOrDefault(item => item.Id == loan.CopyId);
            var title = copy is null ? "Copy" : store.Titles.SingleOrDefault(item => item.Id == copy.TitleId)?.Name ?? "Title";
            var member = store.Members.SingleOrDefault(item => item.Id == loan.MemberId)?.Name ?? "Member";
            items.Add(new FeedItem(loan.IssuedOn, 0, "Loan", $"Issued {title} to {member}"));
            if (loan.ReturnedOn is DateOnly returned)
                items.Add(new FeedItem(returned, 1, "Loan", $"Returned {title} · {loan.Disposition}"));
        }

        foreach (var order in store.Repairs)
        {
            var title = store.Titles.SingleOrDefault(item => item.Id == order.TitleId)?.Name ?? "Title";
            foreach (var step in order.Events)
                items.Add(new FeedItem(step.OccurredOn, 2, "Repair", $"{title} · {Stage(step.Stage)}"));
        }

        foreach (var review in store.Reviews)
        {
            var title = store.Titles.SingleOrDefault(item => item.Id == review.TitleId)?.Name ?? "Title";
            var member = store.Members.SingleOrDefault(item => item.Id == review.MemberId)?.Name ?? "Member";
            items.Add(new FeedItem(review.WrittenOn, 3, "Review", $"{member} rated {title} {review.Rating}/5"));
        }

        return items
            .OrderByDescending(item => item.Day)
            .ThenByDescending(item => item.Rank)
            .Take(12)
            .ToList();
    }

    public static string Stage(RepairStage stage) => stage switch
    {
        RepairStage.Queued => "Queued",
        RepairStage.InRepair => "In repair",
        RepairStage.Ready => "Ready",
        RepairStage.Returned => "On the shelf",
        RepairStage.WrittenOff => "Written off",
        _ => stage.ToString()
    };
}
