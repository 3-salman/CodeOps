namespace LibraryManagement.Domain.Reporting;

public static class CollectionUtilizationCalculator
{
    public static decimal CalculateUtilizationPercent(
        int totalCopies,
        int loanedCopies,
        int reservedCopies)
    {
        if (totalCopies <= 0)
        {
            return 0m;
        }

        var engaged = Math.Min(totalCopies, Math.Max(0, loanedCopies) + Math.Max(0, reservedCopies));
        return decimal.Round((engaged / (decimal)totalCopies) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal CalculateLoanDaysUtilizationPercent(
        DateTimeOffset windowStart,
        DateTimeOffset windowEnd,
        int totalCopies,
        IEnumerable<(DateTimeOffset StartAt, DateTimeOffset EndAt)> loanIntervals)
    {
        var startUtc = windowStart.ToUniversalTime();
        var endUtc = windowEnd.ToUniversalTime();
        var windowHours = (endUtc - startUtc).TotalHours;

        if (totalCopies <= 0 || windowHours <= 0)
        {
            return 0m;
        }

        var capacityHours = windowHours * totalCopies;
        double usedHours = 0;

        foreach (var interval in loanIntervals)
        {
            var clampedStart = interval.StartAt.ToUniversalTime() < startUtc ? startUtc : interval.StartAt.ToUniversalTime();
            var clampedEnd = interval.EndAt.ToUniversalTime() > endUtc ? endUtc : interval.EndAt.ToUniversalTime();
            if (clampedEnd > clampedStart)
            {
                usedHours += (clampedEnd - clampedStart).TotalHours;
            }
        }

        var pct = Math.Min(100m, (decimal)(usedHours / capacityHours) * 100m);
        return decimal.Round(pct, 2, MidpointRounding.AwayFromZero);
    }
}
