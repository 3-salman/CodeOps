using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Loans.Enums;

namespace LibraryManagement.Domain.Loans.Entities;

public sealed class ConditionCheck
{
    private ConditionCheck()
    {
    }

    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public CheckType Type { get; private set; }
    public CopyCondition Condition { get; private set; }
    public string? Notes { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    public Loan? Loan { get; private set; }

    internal static ConditionCheck Create(
        Guid loanId,
        CheckType type,
        CopyCondition condition,
        string? notes,
        Guid recordedByUserId,
        DateTimeOffset recordedAt)
    {
        return new ConditionCheck
        {
            Id = Guid.NewGuid(),
            LoanId = loanId,
            Type = type,
            Condition = condition,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            RecordedByUserId = recordedByUserId,
            RecordedAt = recordedAt.ToUniversalTime()
        };
    }
}
