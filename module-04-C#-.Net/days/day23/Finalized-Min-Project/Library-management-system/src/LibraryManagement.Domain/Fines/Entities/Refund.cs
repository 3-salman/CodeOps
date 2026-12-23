namespace LibraryManagement.Domain.Fines.Entities;

/// <summary>
/// Append-only refund record linked to a completed payment.
/// </summary>
public sealed class Refund
{
    private Refund()
    {
    }

    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid LoanId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "ETB";
    public string Reason { get; private set; } = string.Empty;
    public string? Reference { get; private set; }
    public DateTimeOffset RefundedAt { get; private set; }
    public Guid RecordedByUserId { get; private set; }

    public static Refund Create(
        Guid paymentId,
        Guid loanId,
        decimal amount,
        string currency,
        string reason,
        string? reference,
        DateTimeOffset refundedAt,
        Guid recordedByUserId)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Refund amount must be positive.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Refund reason is required.", nameof(reason));
        }

        return new Refund
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            LoanId = loanId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Currency = string.IsNullOrWhiteSpace(currency) ? "ETB" : currency.Trim().ToUpperInvariant(),
            Reason = reason.Trim(),
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            RefundedAt = refundedAt.ToUniversalTime(),
            RecordedByUserId = recordedByUserId
        };
    }
}
