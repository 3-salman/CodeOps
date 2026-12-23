using LibraryManagement.Application.Features.Reservations.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Reservations.Interfaces;

public interface IReservationService
{
    Task<Result<PagedResponse<ReservationResponse>>> GetReservationsAsync(
        ReservationListFilter filter,
        CancellationToken cancellationToken = default);

    Task<Result<ReservationResponse>> GetReservationByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<ReservationResponse>> CreateReservationAsync(
        CreateReservationRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<ReservationResponse>> MarkReadyForPickupAsync(
        Guid id,
        MarkReservationReadyRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<ReservationResponse>> CancelReservationAsync(
        Guid id,
        CancelReservationRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<ExpireStaleHoldsResponse>> ExpireStaleHoldsAsync(
        Guid? actorUserId = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
