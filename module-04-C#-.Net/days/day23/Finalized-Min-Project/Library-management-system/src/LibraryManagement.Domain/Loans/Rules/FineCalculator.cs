namespace LibraryManagement.Domain.Loans.Rules;

public sealed record FinePolicy(
    int GracePeriodDays,
    decimal DailyLateFee,
    decimal MaxLateFeeMultiplierOfReplacement,
    decimal TaxRatePercent);

public sealed record LoanFineBreakdown(
    int LateDaysCharged,
    decimal LateFee,
    decimal DamageOrLossFee,
    decimal Discount,
    decimal TaxAmount,
    decimal TotalDue);

/// <summary>
/// Calculates overdue late fees (with grace period and replacement-cost cap), damage/loss fees, waivers, and tax.
/// </summary>
public static class FineCalculator
{
    public static decimal CalculateLateFee(
        DateTimeOffset dueAt,
        DateTimeOffset returnedAt,
        decimal replacementCost,
        int gracePeriodDays,
        decimal dailyLateFee,
        decimal maxMultiplierOfReplacement,
        out int lateDaysCharged)
    {
        if (replacementCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(replacementCost), "Replacement cost must be positive.");
        }

        if (gracePeriodDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gracePeriodDays), "Grace period cannot be negative.");
        }

        if (dailyLateFee < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyLateFee), "Daily late fee cannot be negative.");
        }

        if (maxMultiplierOfReplacement < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxMultiplierOfReplacement), "Cap multiplier cannot be negative.");
        }

        var graceDeadline = dueAt.ToUniversalTime().AddDays(gracePeriodDays);
        var actualUtc = returnedAt.ToUniversalTime();

        if (actualUtc <= graceDeadline || dailyLateFee == 0m)
        {
            lateDaysCharged = 0;
            return 0m;
        }

        var lateSpan = actualUtc - graceDeadline;
        lateDaysCharged = (int)Math.Ceiling(lateSpan.TotalDays);

        var rawFee = lateDaysCharged * dailyLateFee;
        var cap = maxMultiplierOfReplacement > 0m
            ? replacementCost * maxMultiplierOfReplacement
            : rawFee;

        var finalFee = Math.Min(rawFee, cap);
        return decimal.Round(finalFee, 2, MidpointRounding.AwayFromZero);
    }

    public static LoanFineBreakdown CalculateReturnCharges(
        DateTimeOffset dueAt,
        DateTimeOffset returnedAt,
        decimal replacementCost,
        decimal damageOrLossFee,
        decimal discount,
        FinePolicy policy)
    {
        if (damageOrLossFee < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damageOrLossFee), "Damage or loss fee cannot be negative.");
        }

        if (discount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(discount), "Discount cannot be negative.");
        }

        if (policy.TaxRatePercent < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(policy), "Tax rate cannot be negative.");
        }

        var lateFee = CalculateLateFee(
            dueAt,
            returnedAt,
            replacementCost,
            policy.GracePeriodDays,
            policy.DailyLateFee,
            policy.MaxLateFeeMultiplierOfReplacement,
            out var lateDaysCharged);

        var normalizedDamage = decimal.Round(damageOrLossFee, 2, MidpointRounding.AwayFromZero);
        var normalizedDiscount = decimal.Round(discount, 2, MidpointRounding.AwayFromZero);

        var preDiscountSubtotal = lateFee + normalizedDamage;
        if (normalizedDiscount > preDiscountSubtotal)
        {
            throw new ArgumentOutOfRangeException(nameof(discount), "Discount cannot exceed total fines.");
        }

        var taxableAmount = preDiscountSubtotal - normalizedDiscount;
        var taxAmount = decimal.Round(
            taxableAmount * (policy.TaxRatePercent / 100m),
            2,
            MidpointRounding.AwayFromZero);
        var totalDue = decimal.Round(taxableAmount + taxAmount, 2, MidpointRounding.AwayFromZero);

        return new LoanFineBreakdown(
            lateDaysCharged,
            lateFee,
            normalizedDamage,
            normalizedDiscount,
            taxAmount,
            totalDue);
    }
}
