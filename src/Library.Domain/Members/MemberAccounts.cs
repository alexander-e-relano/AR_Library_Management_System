namespace Library.Domain;

public static class MemberAccounts
{
    public static decimal Balance(LibraryStore store, Guid memberId)
    {
        ArgumentNullException.ThrowIfNull(store);
        var charges = store.Charges.Where(charge => charge.MemberId == memberId).Sum(charge => charge.Amount);
        var payments = store.Payments.Where(payment => payment.MemberId == memberId).Sum(payment => payment.Amount);
        return charges - payments;
    }

    public static Payment RecordPayment(
        LibraryStore store,
        Guid memberId,
        decimal amount,
        DateOnly paidOn,
        string? note)
    {
        ArgumentNullException.ThrowIfNull(store);
        _ = MemberService.Require(store, memberId);

        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded <= 0)
            throw new DomainException("Payment amount must be greater than zero.");

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            MemberId = memberId,
            Amount = rounded,
            PaidOn = paidOn,
            Note = note?.Trim() ?? ""
        };
        store.Payments.Add(payment);
        return payment;
    }

    public static IReadOnlyList<AccountLine> Statement(LibraryStore store, Guid memberId)
    {
        ArgumentNullException.ThrowIfNull(store);
        _ = MemberService.Require(store, memberId);

        var events = new List<(DateOnly Date, int Sort, string Description, decimal Debit, decimal Credit)>();
        foreach (var charge in store.Charges.Where(charge => charge.MemberId == memberId))
            events.Add((charge.AssessedOn, 0, charge.Description, charge.Amount, 0m));

        foreach (var payment in store.Payments.Where(payment => payment.MemberId == memberId))
        {
            var description = string.IsNullOrWhiteSpace(payment.Note) ? "Payment" : $"Payment, {payment.Note}";
            events.Add((payment.PaidOn, 1, description, 0m, payment.Amount));
        }

        var balance = 0m;
        var lines = new List<AccountLine>();
        foreach (var entry in events.OrderBy(item => item.Date).ThenBy(item => item.Sort))
        {
            balance += entry.Debit - entry.Credit;
            lines.Add(new AccountLine(entry.Date, entry.Description, entry.Debit, entry.Credit, balance));
        }

        return lines;
    }
}
