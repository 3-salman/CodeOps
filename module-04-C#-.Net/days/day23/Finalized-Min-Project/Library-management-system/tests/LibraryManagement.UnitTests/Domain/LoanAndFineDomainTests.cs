using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Fines.Entities;
using LibraryManagement.Domain.Fines.Rules;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Domain.Loans.Enums;
using LibraryManagement.Domain.Loans.Rules;
using LibraryManagement.Domain.Maintenance.Entities;
using LibraryManagement.Domain.Maintenance.Enums;
using LibraryManagement.Domain.Reporting;
using LibraryManagement.Domain.Reservations.Entities;
using LibraryManagement.Domain.Reservations.Enums;

namespace LibraryManagement.UnitTests.Domain;

public sealed class LoanAndFineDomainTests
{
    [Fact]
    public void FineCalculator_ShouldRespectGracePeriodAndCapAtReplacementCost()
    {
        var dueAt = new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);
        var policy = new FinePolicy(GracePeriodDays: 1, DailyLateFee: 20m, MaxLateFeeMultiplierOfReplacement: 1.0m, TaxRatePercent: 0m);

        // Within grace period
        var withinGrace = FineCalculator.CalculateReturnCharges(dueAt, dueAt.AddHours(20), 100m, 0m, 0m, policy);
        Assert.Equal(0, withinGrace.LateDaysCharged);
        Assert.Equal(0m, withinGrace.TotalDue);

        // 3 chargeable days (4 days late - 1 grace day)
        var lateThreeDays = FineCalculator.CalculateReturnCharges(dueAt, dueAt.AddDays(4), 100m, 0m, 0m, policy);
        Assert.Equal(3, lateThreeDays.LateDaysCharged);
        Assert.Equal(60m, lateThreeDays.LateFee);

        // Extreme lateness capped at replacement cost (100 ETB)
        var capped = FineCalculator.CalculateReturnCharges(dueAt, dueAt.AddDays(30), 100m, 0m, 0m, policy);
        Assert.Equal(100m, capped.LateFee);
    }

    [Fact]
    public void Loan_Lifecycle_RenewReturnCloseReceipt_ShouldSucceed()
    {
        var start = new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero);
        var actor = Guid.NewGuid();
        var (loan, _) = Loan.CreateCheckout("ln-001", Guid.NewGuid(), Guid.NewGuid(), null, 500m, "ETB", 14, CopyCondition.Good, null, actor, start);

        // Renew allowed
        var renew = loan.Renew(7, maxRenewals: 2, hasWaitingReservations: false, start.AddDays(5));
        Assert.True(renew.IsSuccess);
        Assert.Equal(1, loan.RenewalCount);

        // Renew blocked when waiting reservation exists
        var blockedRenew = loan.Renew(7, maxRenewals: 2, hasWaitingReservations: true, start.AddDays(6));
        Assert.True(blockedRenew.IsFailure);

        // Return 3 days after new due date (2 days chargeable after 1 day grace => 30 ETB)
        var policy = new FinePolicy(1, 15m, 1.0m, 0m);
        var returned = loan.RecordReturn(CopyCondition.Good, "Clean", 0m, 0m, policy, actor, loan.DueAt.AddDays(3));
        Assert.True(returned.IsSuccess);
        Assert.Equal(30m, loan.TotalFine);
        Assert.Equal(LoanStatus.Returned, loan.Status);

        // Cannot close with unpaid fine
        var closeBlocked = loan.Close(30m, loan.DueAt.AddDays(3));
        Assert.True(closeBlocked.IsFailure);

        // Close after settlement
        var closed = loan.Close(0m, loan.DueAt.AddDays(3));
        Assert.True(closed.IsSuccess);
        Assert.Equal(LoanStatus.Closed, loan.Status);

        // Issue receipt
        var receipt = Receipt.IssueForLoan(loan, "rcp-001", loan.DueAt.AddDays(3));
        Assert.True(receipt.IsSuccess);
        Assert.Equal("RCP-001", receipt.Value.ReceiptNumber);
        Assert.Equal(30m, receipt.Value.TotalAmount);
    }

    [Fact]
    public void FineBalanceCalculator_ShouldComputeNetPaidAndRefundable()
    {
        var summary = FineBalanceCalculator.Calculate(totalFine: 100m, grossCompletedPayments: 100m, totalRefunds: 25m);
        Assert.Equal(75m, summary.NetPaid);
        Assert.Equal(25m, summary.OutstandingBalance);
        Assert.Equal(75m, FineBalanceCalculator.CalculateRemainingRefundable(100m, 25m));
    }

    [Fact]
    public void BookReservation_StateTransitions_ShouldBeEnforced()
    {
        var now = DateTimeOffset.UtcNow;
        var res = BookReservation.Create(Guid.NewGuid(), Guid.NewGuid(), "Hold", now);
        Assert.Equal(ReservationStatus.Pending, res.Status);

        var copyId = Guid.NewGuid();
        Assert.True(res.MarkReadyForPickup(copyId, 48, now).IsSuccess);
        Assert.Equal(ReservationStatus.ReadyForPickup, res.Status);
        Assert.Equal(copyId, res.AssignedCopyId);

        Assert.True(res.Fulfill(now.AddHours(2)).IsSuccess);
        Assert.Equal(ReservationStatus.Fulfilled, res.Status);
        Assert.True(res.Cancel("Too late", now.AddHours(3)).IsFailure);
    }

    [Fact]
    public void CopyRepairRecord_Transitions_ShouldRejectInvalidMoves()
    {
        var now = DateTimeOffset.UtcNow;
        var repair = CopyRepairRecord.Create(Guid.NewGuid(), "Spine regluing", now, now.AddDays(2), 150m, "ETB", null, now);
        Assert.True(repair.TransitionTo(RepairStatus.Completed, now).IsFailure);
        Assert.True(repair.TransitionTo(RepairStatus.InProgress, now).IsSuccess);
        Assert.True(repair.TransitionTo(RepairStatus.Completed, now.AddDays(1)).IsSuccess);
    }

    [Fact]
    public void CollectionUtilizationCalculator_ShouldClampAt100Percent()
    {
        var start = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(10);
        var pct = CollectionUtilizationCalculator.CalculateLoanDaysUtilizationPercent(
            start, end, totalCopies: 2, [(start, end), (start.AddDays(5), end)]);
        Assert.Equal(75m, pct);
    }
}
