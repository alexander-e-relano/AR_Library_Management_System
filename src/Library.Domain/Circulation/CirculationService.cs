using System.Globalization;

namespace Library.Domain;

public sealed record ReturnResult(Loan Loan, decimal OverdueFine, decimal Penalty, bool WrittenOff, bool SentToRepair);

public static class CirculationService
{
    public static Loan Issue(LibraryStore store, Guid memberId, string barcode, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);

        if (string.IsNullOrWhiteSpace(barcode))
            throw new DomainException("Enter a barcode.");

        var member = MemberService.Require(store, memberId);
        var copy = RequireCopy(store, barcode);
        ValidateIssue(store, member, copy, asOf);

        var loan = new Loan
        {
            Id = Guid.NewGuid(),
            CopyId = copy.Id,
            MemberId = member.Id,
            IssuedOn = asOf,
            DueOn = asOf.AddDays(store.Policy.LoanPeriodDays)
        };
        store.Loans.Add(loan);
        copy.Status = CopyStatus.OnLoan;
        return loan;
    }

    public static ReturnResult Return(LibraryStore store, Guid loanId, ReturnDisposition disposition, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(store);
        var loan = store.Loans.SingleOrDefault(item => item.Id == loanId)
            ?? throw new DomainException("Loan not found.");
        if (loan.ReturnedOn is not null)
            throw new DomainException("This loan is already returned.");
        if (!Enum.IsDefined(disposition))
            throw new DomainException("Choose how the copy was returned.");

        var copy = store.Copies.SingleOrDefault(item => item.Id == loan.CopyId)
            ?? throw new DomainException("Copy not found.");
        if (asOf < loan.IssuedOn)
            throw new DomainException("Return date cannot be before the issue date.");

        var days = FineCalculator.DaysLate(loan.DueOn, asOf);
        var overdue = decimal.Round(
            FineCalculator.OverdueFine(loan.DueOn, asOf, store.Policy.DailyFineRate),
            2,
            MidpointRounding.AwayFromZero);
        var penalty = disposition switch
        {
            ReturnDisposition.Damaged => decimal.Round(store.Policy.DamageFee, 2, MidpointRounding.AwayFromZero),
            ReturnDisposition.Lost => decimal.Round(store.Policy.LossFee, 2, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (disposition is ReturnDisposition.Damaged or ReturnDisposition.Lost &&
            StockLedger.OnHand(store, copy.TitleId) < 1)
            throw new DomainException("On-hand stock for this title is already zero, so it cannot be written off.");

        loan.ReturnedOn = asOf;
        loan.Disposition = disposition;

        if (overdue > 0)
        {
            var rate = store.Policy.DailyFineRate.ToString("0.00", CultureInfo.InvariantCulture);
            store.Charges.Add(NewCharge(
                loan,
                ChargeKind.OverdueFine,
                overdue,
                asOf,
                $"Overdue fine, {days} days at {rate} per day"));
        }

        if (penalty > 0)
        {
            var kind = disposition == ReturnDisposition.Damaged ? ChargeKind.Damage : ChargeKind.Loss;
            var description = disposition == ReturnDisposition.Damaged ? "Damage fee" : "Loss replacement fee";
            store.Charges.Add(NewCharge(loan, kind, penalty, asOf, description));
        }

        var writtenOff = disposition == ReturnDisposition.Lost;
        var sentToRepair = disposition == ReturnDisposition.Damaged;
        if (writtenOff)
        {
            InventoryService.AppendWriteOff(store, copy, asOf, loan.Id, "Write-off, returned lost");
        }
        else if (sentToRepair)
        {
            copy.Condition = CopyCondition.Poor;
            RepairService.Begin(store, copy, asOf, "Returned damaged");
        }
        else
        {
            copy.Status = CopyStatus.Available;
        }

        return new ReturnResult(loan, overdue, penalty, writtenOff, sentToRepair);
    }

    public static void UpdatePolicy(LibraryStore store, CirculationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(policy);

        if (policy.MaxOpenLoans < 1)
            throw new DomainException("The open loan limit must be at least 1.");
        if (policy.LoanPeriodDays < 1)
            throw new DomainException("The loan period must be at least 1 day.");
        if (policy.DailyFineRate < 0 || policy.DamageFee < 0 || policy.LossFee < 0)
            throw new DomainException("Fees cannot be negative.");

        store.Policy = policy;
    }

    private static void ValidateIssue(LibraryStore store, Member member, Copy copy, DateOnly asOf)
    {
        if (!member.CanBorrow(asOf))
            throw new DomainException("Expired members cannot borrow.");

        var openLoans = store.Loans
            .Where(loan => loan.MemberId == member.Id && loan.IsOpen)
            .ToList();
        if (openLoans.Count >= store.Policy.MaxOpenLoans)
            throw new DomainException($"This member already has {openLoans.Count} open loans. The limit is {store.Policy.MaxOpenLoans}.");

        if (copy.Status == CopyStatus.OnLoan || store.Loans.Any(loan => loan.CopyId == copy.Id && loan.IsOpen))
            throw new DomainException("This copy is already on loan.");
        if (copy.Status == CopyStatus.InRepair)
            throw new DomainException("This copy is in repair.");
        if (copy.Status == CopyStatus.WrittenOff)
            throw new DomainException("This copy has been written off.");
        if (copy.Status != CopyStatus.Available)
            throw new DomainException("This copy is not available.");

        var openCopyIds = openLoans.Select(loan => loan.CopyId).ToHashSet();
        if (store.Copies.Any(item => openCopyIds.Contains(item.Id) && item.TitleId == copy.TitleId))
            throw new DomainException("This member already has this title on loan.");
    }

    private static Copy RequireCopy(LibraryStore store, string barcode)
    {
        var trimmed = barcode.Trim();
        return store.Copies.SingleOrDefault(copy => string.Equals(copy.Barcode, trimmed, StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException("No copy has that barcode.");
    }

    private static Charge NewCharge(Loan loan, ChargeKind kind, decimal amount, DateOnly asOf, string description) =>
        new()
        {
            Id = Guid.NewGuid(),
            MemberId = loan.MemberId,
            LoanId = loan.Id,
            Kind = kind,
            Amount = amount,
            AssessedOn = asOf,
            Description = description
        };
}
