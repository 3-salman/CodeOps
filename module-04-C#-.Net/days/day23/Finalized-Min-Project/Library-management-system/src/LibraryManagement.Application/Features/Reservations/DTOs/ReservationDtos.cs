using LibraryManagement.Domain.Reservations.Enums;

namespace LibraryManagement.Application.Features.Reservations.DTOs;

public sealed record ReservationResponse(
    Guid Id,
    Guid MemberId,
    string MemberName,
    string MemberCardNumber,
    Guid BookId,
    string BookTitle,
    string BookIsbn,
    Guid? AssignedCopyId,
    string? AssignedCopyBarcode,
    ReservationStatus Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ReadyAt,
    DateTimeOffset? PickupExpiresAt,
    string? Notes,
    string? CancellationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateReservationRequest(
    Guid MemberId,
    Guid BookId,
    string? Notes = null);

public sealed record MarkReservationReadyRequest(Guid? CopyId = null);

public sealed record CancelReservationRequest(string? Reason = null);

public sealed record ReservationListFilter(
    ReservationStatus? Status = null,
    Guid? MemberId = null,
    Guid? BookId = null,
    int Page = 1,
    int PageSize = 20);

public sealed record ExpireStaleHoldsResponse(int ExpiredCount, int ReleasedCopiesCount);
