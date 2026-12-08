namespace Library.Domain.Tests;

public class CirculationTests
{
    [Fact]
    public void Issue_SetsDueDateFourteenDaysOut_AndDoesNotTouchTheLedger()
    {
        var (store, member, _, copy) = Desk.Single();
        var ledger = store.Ledger.Count;

        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);

        Assert.Equal(Desk.Today, loan.IssuedOn);
        Assert.Equal(Desk.Today.AddDays(14), loan.DueOn);
        Assert.Equal(CopyStatus.OnLoan, copy.Status);
        Assert.Equal(ledger, store.Ledger.Count);
        Assert.Equal(1, StockLedger.OnHand(store, copy.TitleId));
    }

    [Fact]
    public void Issue_RejectsTheSeventhOpenLoan_WithoutChangingState()
    {
        var store = Desk.Many(7, 1, out var member, out var copies);
        for (var i = 0; i < 6; i++)
            CirculationService.Issue(store, member.Id, copies[i].Barcode, Desk.Today);

        var loans = store.Loans.Count;
        var exception = Assert.Throws<DomainException>(() =>
            CirculationService.Issue(store, member.Id, copies[6].Barcode, Desk.Today));

        Assert.Contains("limit is 6", exception.Message);
        Assert.Equal(loans, store.Loans.Count);
        Assert.Equal(CopyStatus.Available, copies[6].Status);
    }

    [Fact]
    public void Issue_RejectsACopyThatIsAlreadyOnLoan()
    {
        var (store, member, title, copy) = Desk.Single();
        CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);
        var other = MemberService.Register(store, "Paolo Reyes", MembershipTier.Standard, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);

        var exception = Assert.Throws<DomainException>(() =>
            CirculationService.Issue(store, other.Id, copy.Barcode.ToLowerInvariant(), Desk.Today));

        Assert.Contains("already on loan", exception.Message);
        Assert.Single(store.Loans);
        Assert.Equal(CopyStatus.OnLoan, copy.Status);
        Assert.Equal(title.Id, copy.TitleId);
    }

    [Fact]
    public void Issue_RejectsASecondCopyOfTheSameTitle()
    {
        var store = Desk.Many(1, 2, out var member, out var copies);

        CirculationService.Issue(store, member.Id, copies[0].Barcode, Desk.Today);
        var exception = Assert.Throws<DomainException>(() =>
            CirculationService.Issue(store, member.Id, copies[1].Barcode, Desk.Today));

        Assert.Contains("already has this title", exception.Message);
        Assert.Single(store.Loans);
        Assert.Equal(CopyStatus.Available, copies[1].Status);
    }

    [Fact]
    public void Issue_RejectsAnExpiredMember_AndAMemberPastExpiry()
    {
        var (store, _, _, copy) = Desk.Single(copies: 2);
        var expired = MemberService.Register(store, "Bea Navarro", MembershipTier.Student, Desk.Today.AddYears(-2), Desk.Today.AddDays(-1), Desk.Today);
        Assert.Equal(MemberStatus.Expired, expired.Status);

        var markedActive = MemberService.Register(
            store,
            "Omar Villanueva",
            MembershipTier.Standard,
            Desk.Today.AddYears(-1),
            Desk.Today.AddDays(-1),
            Desk.Today.AddDays(-10));
        Assert.Equal(MemberStatus.Active, markedActive.Status);

        Assert.Throws<DomainException>(() => CirculationService.Issue(store, expired.Id, copy.Barcode, Desk.Today));
        Assert.Throws<DomainException>(() => CirculationService.Issue(store, markedActive.Id, copy.Barcode, Desk.Today));
        Assert.DoesNotContain(store.Loans, loan => loan.MemberId == expired.Id || loan.MemberId == markedActive.Id);
        Assert.Equal(CopyStatus.Available, copy.Status);
    }

    [Fact]
    public void Return_PostsTheOverdueFine_AndALaterPaymentReducesTheBalance()
    {
        var (store, member, _, copy) = Desk.Single();
        var issued = new DateOnly(2026, 1, 1);
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, issued);

        var result = CirculationService.Return(store, loan.Id, ReturnDisposition.Good, loan.DueOn.AddDays(6));

        Assert.Equal(60m, result.OverdueFine);
        Assert.Equal(0m, result.Penalty);
        Assert.False(result.WrittenOff);
        Assert.Equal(CopyStatus.Available, copy.Status);
        Assert.Equal(60m, MemberAccounts.Balance(store, member.Id));
        Assert.Equal(store.Ledger.Count(entry => entry.Type == LedgerEntryType.Receipt), store.Ledger.Count);

        MemberAccounts.RecordPayment(store, member.Id, 25m, loan.DueOn.AddDays(7), "Cash");
        Assert.Equal(35m, MemberAccounts.Balance(store, member.Id));
        var statement = MemberAccounts.Statement(store, member.Id);
        Assert.Equal(35m, statement[^1].Balance);
    }

    [Fact]
    public void Return_OnTheDueDate_PostsNoFine()
    {
        var (store, member, _, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);
        var charges = store.Charges.Count;

        var result = CirculationService.Return(store, loan.Id, ReturnDisposition.Good, loan.DueOn);

        Assert.Equal(0m, result.OverdueFine);
        Assert.Equal(charges, store.Charges.Count);
        Assert.Equal(0m, MemberAccounts.Balance(store, member.Id));
    }

    [Fact]
    public void Return_UsesTheRateInForce_WhenThePolicyChanges()
    {
        var (store, member, _, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today);
        store.Policy.DailyFineRate = 2.5m;

        var result = CirculationService.Return(store, loan.Id, ReturnDisposition.Good, loan.DueOn.AddDays(4));

        Assert.Equal(10m, result.OverdueFine);
    }

    [Fact]
    public void Return_DamagedOrLost_PostsAChargeAndAWriteOff()
    {
        var (store, member, title, first) = Desk.Single(copies: 2, unitCost: 100m);
        var second = store.Copies.Single(copy => copy.Id != first.Id);
        var damaged = CirculationService.Issue(store, member.Id, first.Barcode, Desk.Today.AddDays(-20));
        var other = MemberService.Register(store, "Andrea Lim", MembershipTier.Staff, Desk.Today.AddYears(-1), Desk.Today.AddYears(1), Desk.Today);
        var lost = CirculationService.Issue(store, other.Id, second.Barcode, Desk.Today.AddDays(-16));

        var damage = CirculationService.Return(store, damaged.Id, ReturnDisposition.Damaged, Desk.Today);
        var loss = CirculationService.Return(store, lost.Id, ReturnDisposition.Lost, Desk.Today);

        Assert.Equal(500m, damage.Penalty);
        Assert.True(damage.SentToRepair);
        Assert.False(damage.WrittenOff);
        Assert.Equal(1500m, loss.Penalty);
        Assert.Equal(CopyStatus.InRepair, first.Status);
        Assert.Equal(CopyCondition.Poor, first.Condition);
        Assert.Equal(CopyStatus.WrittenOff, second.Status);
        Assert.Equal(1, store.Ledger.Count(entry => entry.Type == LedgerEntryType.WriteOff && entry.Quantity == -1));
        Assert.Equal(1, store.Ledger.Count(entry => entry.Type == LedgerEntryType.RepairOut && entry.Quantity == -1));
        Assert.Equal(0, StockLedger.OnHand(store, title.Id));
        Assert.Contains(store.Charges, charge => charge.Kind == ChargeKind.Damage);
        Assert.Contains(store.Charges, charge => charge.Kind == ChargeKind.Loss);
        Desk.AssertStockMatchesCopies(store);
    }

    [Fact]
    public void Return_OfAClosedLoan_DoesNotPostAnotherCharge()
    {
        var (store, member, _, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today.AddDays(-20));
        CirculationService.Return(store, loan.Id, ReturnDisposition.Good, Desk.Today);
        var charges = store.Charges.Count;
        var ledger = store.Ledger.Count;

        var exception = Assert.Throws<DomainException>(() =>
            CirculationService.Return(store, loan.Id, ReturnDisposition.Lost, Desk.Today));

        Assert.Contains("already returned", exception.Message);
        Assert.Equal(charges, store.Charges.Count);
        Assert.Equal(ledger, store.Ledger.Count);
        Assert.Equal(CopyStatus.Available, copy.Status);
    }

    [Fact]
    public void Issue_RejectsAWrittenOffCopy()
    {
        var (store, member, _, copy) = Desk.Single();
        var loan = CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today.AddDays(-3));
        CirculationService.Return(store, loan.Id, ReturnDisposition.Lost, Desk.Today);

        var exception = Assert.Throws<DomainException>(() =>
            CirculationService.Issue(store, member.Id, copy.Barcode, Desk.Today));

        Assert.Contains("written off", exception.Message);
        Assert.Equal(1, store.Loans.Count(item => item.IsOpen == false));
        Assert.DoesNotContain(store.Loans, item => item.IsOpen);
    }
}
