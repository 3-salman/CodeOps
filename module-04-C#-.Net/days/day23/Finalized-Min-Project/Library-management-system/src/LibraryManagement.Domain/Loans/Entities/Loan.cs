using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Loans.Enums;
using LibraryManagement.Domain.Loans.Rules;

namespace LibraryManagement.Domain.Loans.Entities;

public sealed class Loan
{
    private Loan()
    {
    }

    public Guid Id { get; private set; }
    public string LoanNumber { get; private set; } = string.Empty;
    public Guid? ReservationId { get; private set; }
    public Guid MemberId { get; private set; }
    public Guid BookCopyId { get; private set; }
    public LoanStatus Status { get; private set; }
    public DateTimeOffset CheckedOutAt { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }
    public int RenewalCount { get; private set; }
    public string Currency { get; private set; } = "ETB";
    public decimal ReplacementCostSnapshot { get; private set; }
    public int LateDaysCharged { get; private set; }
    public decimal LateFee { get; private set; }
    public decimal DamageOrLossFee { get; private set; }
    public decimal Discount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalFine { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public ICollection<ConditionCheck> ConditionChecks { get; private set; } = [];

    public static (Loan Loan, ConditionCheck CheckoutCheck) CreateCheckout(
        string loanNumber,
        Guid memberId,
        Guid bookCopyId,
        Guid? reservationId,
        decimal replacementCostSnapshot,
        string currency,
        int loanDays,
        CopyCondition checkoutCondition,
        string? checkoutNotes,
        Guid actorUserId,
        DateTimeOffset checkedOutAt)
    {
        if (string.IsNullOrWhiteSpace(loanNumber))
        {
            throw new ArgumentException("Loan number is required.", nameof(loanNumber));
        }

        if (replacementCostSnapshot <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(replacementCostSnapshot), "Replacement cost snapshot must be positive.");
        }

        if (loanDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(loanDays), "Loan days must be positive.");
        }

        var utcNow = checkedOutAt.ToUniversalTime();
        var loan = new Loan
        {
            Id = Guid.NewGuid(),
            LoanNumber = loanNumber.Trim().ToUpperInvariant(),
            ReservationId = reservationId,
            MemberId = memberId,
            BookCopyId = bookCopyId,
            Status = LoanStatus.Active,
            CheckedOutAt = utcNow,
            DueAt = utcNow.AddDays(loanDays),
            RenewalCount = 0,
            Currency = string.IsNullOrWhiteSpace(currency) ? "ETB" : currency.Trim().ToUpperInvariant(),
            ReplacementCostSnapshot = decimal.Round(replacementCostSnapshot, 2, MidpointRounding.AwayFromZero),
            Notes = string.IsNullOrWhiteSpace(checkoutNotes) ? null : checkoutNotes.Trim(),
            CreatedAt = utcNow
        };

        var check = ConditionCheck.Create(loan.Id, CheckType.Checkout, checkoutCondition, checkoutNotes, actorUserId, utcNow);
        loan.ConditionChecks.Add(check);
        return (loan, check);
    }

    public Result Renew(int additionalDays, int maxRenewals, bool hasWaitingReservations, DateTimeOffset nowUtc)
    {
        if (Status != LoanStatus.Active)
        {
            return Result.Failure(
                Error.Conflict("invalid_loan_status", $"Only Active loans can be renewed (current: {Status})."));
        }

        if (additionalDays <= 0)
        {
            return Result.Failure(Error.Validation("invalid_extension_days", "Extension days must be greater than zero."));
        }

        if (RenewalCount >= maxRenewals)
        {
            return Result.Failure(
                Error.Conflict("max_renewals_reached", $"Loan has reached the maximum of {maxRenewals} renewals."));
        }

        if (hasWaitingReservations)
        {
            return Result.Failure(
                Error.Conflict("book_has_waiting_reservations", "Cannot renew this loan because another member has an active reservation for the book."));
        }

        var utcNow = nowUtc.ToUniversalTime();
        if (utcNow > DueAt)
        {
            return Result.Failure(
                Error.Conflict("loan_overdue", "Overdue loans cannot be renewed. Return the copy first."));
        }

        DueAt = DueAt.AddDays(additionalDays);
        RenewalCount += 1;
        UpdatedAt = utcNow;
        return Result.Success();
    }

    public Result<ConditionCheck> RecordReturn(
        CopyCondition returnCondition,
        string? returnNotes,
        decimal damageFee,
        decimal discount,
        FinePolicy policy,
        Guid actorUserId,
        DateTimeOffset returnedAt)
    {
        if (Status != LoanStatus.Active && Status != LoanStatus.Disputed)
        {
            return Result.Failure<ConditionCheck>(
                Error.Conflict("invalid_loan_status", $"Cannot return a loan in status {Status}."));
        }

        if (damageFee < 0)
        {
            return Result.Failure<ConditionCheck>(
                Error.Validation("invalid_damage_fee", "Damage fee cannot be negative."));
        }

        if (discount < 0)
        {
            return Result.Failure<ConditionCheck>(
                Error.Validation("invalid_discount", "Discount cannot be negative."));
        }

        var utcReturn = returnedAt.ToUniversalTime();
        if (utcReturn < CheckedOutAt)
        {
            return Result.Failure<ConditionCheck>(
                Error.Validation("invalid_return_time", "Return timestamp cannot be before checkout timestamp."));
        }

        LoanFineBreakdown breakdown;
        try
        {
            breakdown = FineCalculator.CalculateReturnCharges(
                DueAt,
                utcReturn,
                ReplacementCostSnapshot,
                damageFee,
                discount,
                policy);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return Result.Failure<ConditionCheck>(Error.Validation("invalid_fine_calculation", ex.Message));
        }

        ReturnedAt = utcReturn;
        LateDaysCharged = breakdown.LateDaysCharged;
        LateFee = breakdown.LateFee;
        DamageOrLossFee = breakdown.DamageOrLossFee;
        Discount = breakdown.Discount;
        TaxAmount = breakdown.TaxAmount;
        TotalFine = breakdown.TotalDue;
        Status = LoanStatus.Returned;
        UpdatedAt = utcReturn;

        var check = ConditionCheck.Create(Id, CheckType.Return, returnCondition, returnNotes, actorUserId, utcReturn);
        ConditionChecks.Add(check);
        return Result.Success(check);
    }

    public Result MarkLost(decimal? customFee, decimal discount, decimal taxRatePercent, DateTimeOffset nowUtc)
    {
        if (Status is not (LoanStatus.Active or LoanStatus.Disputed))
        {
            return Result.Failure(
                Error.Conflict("invalid_loan_status", $"Only Active or Disputed loans can be marked Lost (current: {Status})."));
        }

        var lossFee = customFee.HasValue && customFee.Value > 0m
            ? decimal.Round(customFee.Value, 2, MidpointRounding.AwayFromZero)
            : ReplacementCostSnapshot;

        var normalizedDiscount = decimal.Round(discount, 2, MidpointRounding.AwayFromZero);
        if (normalizedDiscount < 0 || normalizedDiscount > lossFee)
        {
            return Result.Failure(Error.Validation("invalid_discount", "Discount must be between 0 and the loss fee."));
        }

        var taxable = lossFee - normalizedDiscount;
        var tax = decimal.Round(taxable * (taxRatePercent / 100m), 2, MidpointRounding.AwayFromZero);

        DamageOrLossFee = lossFee;
        Discount = normalizedDiscount;
        TaxAmount = tax;
        TotalFine = decimal.Round(taxable + tax, 2, MidpointRounding.AwayFromZero);
        Status = LoanStatus.Lost;
        UpdatedAt = nowUtc.ToUniversalTime();
        return Result.Success();
    }

    public Result MarkDisputed(string? notes, DateTimeOffset nowUtc)
    {
        if (Status is not (LoanStatus.Active or LoanStatus.Returned))
        {
            return Result.Failure(
                Error.Conflict("invalid_loan_status", $"Cannot mark a loan in status {Status} as Disputed."));
        }

        Status = LoanStatus.Disputed;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes) ? notes.Trim() : $"{Notes} | Disputed: {notes.Trim()}";
        }
        UpdatedAt = nowUtc.ToUniversalTime();
        return Result.Success();
    }

    public Result Close(decimal outstandingBalance, DateTimeOffset nowUtc)
    {
        if (Status is not (LoanStatus.Returned or LoanStatus.Lost))
        {
            return Result.Failure(
                Error.Conflict("invalid_loan_status", $"Only Returned or Lost loans can be closed (current: {Status})."));
        }

        if (outstandingBalance > 0m)
        {
            return Result.Failure(
                Error.Conflict("outstanding_balance", $"Cannot close loan with an outstanding fine balance of {outstandingBalance:0.00} {Currency}."));
        }

        Status = LoanStatus.Closed;
        UpdatedAt = nowUtc.ToUniversalTime();
        return Result.Success();
    }
}
