using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Fines.Interfaces;

public interface IFineBillingService
{
    Task<Result<PaymentResponse>> RecordPaymentAsync(
        Guid loanId,
        RecordPaymentRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<RefundResponse>> RecordRefundAsync(
        Guid loanId,
        Guid paymentId,
        RecordRefundRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<LoanPaymentHistoryResponse>> GetLoanPaymentsAsync(
        Guid loanId,
        CancellationToken cancellationToken = default);

    Task<Result<ReceiptResponse>> IssueReceiptAsync(
        Guid loanId,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<ReceiptResponse>>> GetReceiptsAsync(
        ReceiptListFilter filter,
        CancellationToken cancellationToken = default);

    Task<Result<ReceiptResponse>> GetReceiptByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
