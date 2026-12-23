namespace LibraryManagement.Domain.Fines.Rules;

public sealed record FineBalanceSummary(
    decimal TotalFine,
    decimal GrossPaid,
    decimal TotalRefunded,
    decimal NetPaid,
    decimal OutstandingBalance);

public static class FineBalanceCalculator
{
    public static FineBalanceSummary Calculate(
        decimal totalFine,
        decimal grossCompletedPayments,
        decimal totalRefunds)
    {
        var normalizedFine = decimal.Round(Math.Max(0m, totalFine), 2, MidpointRounding.AwayFromZero);
        var normalizedPaid = decimal.Round(Math.Max(0m, grossCompletedPayments), 2, MidpointRounding.AwayFromZero);
        var normalizedRefunded = decimal.Round(Math.Max(0m, totalRefunds), 2, MidpointRounding.AwayFromZero);
        var netPaid = Math.Max(0m, normalizedPaid - normalizedRefunded);
        var outstanding = Math.Max(0m, decimal.Round(normalizedFine - netPaid, 2, MidpointRounding.AwayFromZero));

        return new FineBalanceSummary(
            normalizedFine,
            normalizedPaid,
            normalizedRefunded,
            netPaid,
            outstanding);
    }

    public static decimal CalculateRemainingRefundable(decimal paymentAmount, decimal alreadyRefunded) =>
        Math.Max(0m, decimal.Round(paymentAmount - alreadyRefunded, 2, MidpointRounding.AwayFromZero));
}
