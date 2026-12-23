using LibraryManagement.Domain.Fines.Enums;

namespace LibraryManagement.Domain.Fines.Entities;

public sealed class Payment
{
    private Payment()
    {
    }

    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "ETB";
    public PaymentMethod Method { get; private set; }
    public string? Reference { get; private set; }
    public PaymentStatus Status { get; private set; }
    public DateTimeOffset PaidAt { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public string? Notes { get; private set; }

    public ICollection<Refund> Refunds { get; private set; } = [];

    public static Payment Create(
        Guid loanId,
        decimal amount,
        string currency,
        PaymentMethod method,
        string? reference,
        PaymentStatus status,
        DateTimeOffset paidAt,
        Guid recordedByUserId,
        string? notes)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be positive.");
        }

        return new Payment
        {
            Id = Guid.NewGuid(),
            LoanId = loanId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Currency = string.IsNullOrWhiteSpace(currency) ? "ETB" : currency.Trim().ToUpperInvariant(),
            Method = method,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            Status = status,
            PaidAt = paidAt.ToUniversalTime(),
            RecordedByUserId = recordedByUserId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };
    }
}
