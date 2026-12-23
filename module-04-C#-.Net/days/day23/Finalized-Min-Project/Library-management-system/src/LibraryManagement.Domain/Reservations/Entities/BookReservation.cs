using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Reservations.Enums;

namespace LibraryManagement.Domain.Reservations.Entities;

public sealed class BookReservation
{
    private BookReservation()
    {
    }

    public Guid Id { get; private set; }
    public Guid MemberId { get; private set; }
    public Guid BookId { get; private set; }
    public Guid? AssignedCopyId { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset? ReadyAt { get; private set; }
    public DateTimeOffset? PickupExpiresAt { get; private set; }
    public string? Notes { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public static BookReservation Create(
        Guid memberId,
        Guid bookId,
        string? notes,
        DateTimeOffset createdAt)
    {
        if (memberId == Guid.Empty)
        {
            throw new ArgumentException("Member ID is required.", nameof(memberId));
        }

        if (bookId == Guid.Empty)
        {
            throw new ArgumentException("Book ID is required.", nameof(bookId));
        }

        var utcNow = createdAt.ToUniversalTime();
        return new BookReservation
        {
            Id = Guid.NewGuid(),
            MemberId = memberId,
            BookId = bookId,
            Status = ReservationStatus.Pending,
            RequestedAt = utcNow,
            Notes = NormalizeOptional(notes),
            CreatedAt = utcNow
        };
    }

    public Result MarkReadyForPickup(Guid copyId, int pickupExpiryHours, DateTimeOffset nowUtc)
    {
        if (Status != ReservationStatus.Pending)
        {
            return Result.Failure(
                Error.Conflict("invalid_reservation_status", $"Only Pending reservations can be marked ReadyForPickup (current: {Status})."));
        }

        if (copyId == Guid.Empty)
        {
            return Result.Failure(Error.Validation("copy_required", "A physical book copy ID must be assigned."));
        }

        var utc = nowUtc.ToUniversalTime();
        AssignedCopyId = copyId;
        Status = ReservationStatus.ReadyForPickup;
        ReadyAt = utc;
        PickupExpiresAt = utc.AddHours(Math.Max(1, pickupExpiryHours));
        UpdatedAt = utc;
        return Result.Success();
    }

    public Result Fulfill(DateTimeOffset nowUtc)
    {
        if (Status != ReservationStatus.ReadyForPickup)
        {
            return Result.Failure(
                Error.Conflict("invalid_reservation_status", $"Only ReadyForPickup reservations can be fulfilled (current: {Status})."));
        }

        var utc = nowUtc.ToUniversalTime();
        Status = ReservationStatus.Fulfilled;
        UpdatedAt = utc;
        return Result.Success();
    }

    public Result Cancel(string? reason, DateTimeOffset nowUtc)
    {
        if (Status is not (ReservationStatus.Pending or ReservationStatus.ReadyForPickup))
        {
            return Result.Failure(
                Error.Conflict("invalid_reservation_status", $"Cannot cancel a reservation in status {Status}."));
        }

        Status = ReservationStatus.Cancelled;
        CancellationReason = NormalizeOptional(reason);
        UpdatedAt = nowUtc.ToUniversalTime();
        return Result.Success();
    }

    public Result Expire(DateTimeOffset nowUtc)
    {
        if (Status is not (ReservationStatus.Pending or ReservationStatus.ReadyForPickup))
        {
            return Result.Failure(
                Error.Conflict("invalid_reservation_status", $"Cannot expire a reservation in status {Status}."));
        }

        Status = ReservationStatus.Expired;
        UpdatedAt = nowUtc.ToUniversalTime();
        return Result.Success();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
