using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Maintenance.Enums;

namespace LibraryManagement.Domain.Maintenance.Entities;

public sealed class CopyRepairRecord
{
    private CopyRepairRecord()
    {
    }

    public Guid Id { get; private set; }
    public Guid BookCopyId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset StartAt { get; private set; }
    public DateTimeOffset EndAt { get; private set; }
    public decimal Cost { get; private set; }
    public string Currency { get; private set; } = "ETB";
    public RepairStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public static CopyRepairRecord Create(
        Guid bookCopyId,
        string description,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        decimal cost,
        string currency,
        string? notes,
        DateTimeOffset createdAt)
    {
        if (bookCopyId == Guid.Empty)
        {
            throw new ArgumentException("Book copy ID is required.", nameof(bookCopyId));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Repair description is required.", nameof(description));
        }

        if (endAt <= startAt)
        {
            throw new ArgumentException("End date must be after start date.", nameof(endAt));
        }

        if (cost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cost), "Repair cost cannot be negative.");
        }

        return new CopyRepairRecord
        {
            Id = Guid.NewGuid(),
            BookCopyId = bookCopyId,
            Description = description.Trim(),
            StartAt = startAt.ToUniversalTime(),
            EndAt = endAt.ToUniversalTime(),
            Cost = decimal.Round(cost, 2, MidpointRounding.AwayFromZero),
            Currency = string.IsNullOrWhiteSpace(currency) ? "ETB" : currency.Trim().ToUpperInvariant(),
            Status = RepairStatus.Scheduled,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = createdAt.ToUniversalTime()
        };
    }

    public Result TransitionTo(RepairStatus nextStatus, DateTimeOffset nowUtc)
    {
        if (Status == nextStatus)
        {
            return Result.Success();
        }

        var allowed = (Status, nextStatus) switch
        {
            (RepairStatus.Scheduled, RepairStatus.InProgress) => true,
            (RepairStatus.Scheduled, RepairStatus.Cancelled) => true,
            (RepairStatus.InProgress, RepairStatus.Completed) => true,
            (RepairStatus.InProgress, RepairStatus.Cancelled) => true,
            _ => false
        };

        if (!allowed)
        {
            return Result.Failure(
                Error.Conflict("invalid_repair_transition", $"Cannot transition repair from {Status} to {nextStatus}."));
        }

        Status = nextStatus;
        UpdatedAt = nowUtc.ToUniversalTime();
        return Result.Success();
    }
}
