using LibraryManagement.Application.Features.Loans.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Loans.Interfaces;

public interface ILoanService
{
    Task<Result<PagedResponse<LoanSummaryResponse>>> GetLoansAsync(
        LoanListFilter filter,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> GetLoanByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> CheckoutAsync(
        CheckoutLoanRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> CheckoutFromReservationAsync(
        Guid reservationId,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> RenewAsync(
        Guid id,
        RenewLoanRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> ReturnAsync(
        Guid id,
        ReturnLoanRequest request,
        Guid actorUserId,
        bool canApplyDiscount,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> MarkLostAsync(
        Guid id,
        MarkLoanLostRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> MarkDisputedAsync(
        Guid id,
        DisputeLoanRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanDetailResponse>> CloseAsync(
        Guid id,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
