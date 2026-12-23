using LibraryManagement.Domain.Fines.Enums;

namespace LibraryManagement.Application.Features.Fines.DTOs;

public sealed record RefundResponse(
    Guid Id,
    Guid PaymentId,
    Guid LoanId,
    decimal Amount,
    string Currency,
    string Reason,
    string? Reference,
    DateTimeOffset RefundedAt,
    Guid RecordedByUserId);

public sealed record PaymentResponse(
    Guid Id,
    Guid LoanId,
    decimal Amount,
    decimal RefundedAmount,
    string Currency,
    PaymentMethod Method,
    string? Reference,
    PaymentStatus Status,
    DateTimeOffset PaidAt,
    Guid RecordedByUserId,
    string? Notes,
    IReadOnlyList<RefundResponse> Refunds);

public sealed record LoanPaymentHistoryResponse(
    Guid LoanId,
    string LoanNumber,
    string Currency,
    decimal TotalFine,
    decimal GrossPaid,
    decimal TotalRefunded,
    decimal NetPaid,
    decimal OutstandingBalance,
    IReadOnlyList<PaymentResponse> Payments);

public sealed record RecordPaymentRequest(
    decimal Amount,
    PaymentMethod Method,
    string? Reference = null,
    string? Notes = null);

public sealed record RecordRefundRequest(
    decimal Amount,
    string Reason,
    string? Reference = null);

public sealed record ReceiptResponse(
    Guid Id,
    Guid LoanId,
    string LoanNumber,
    string ReceiptNumber,
    string MemberName,
    string BookTitle,
    string Currency,
    decimal LateFee,
    decimal DamageOrLossFee,
    decimal Discount,
    decimal TaxAmount,
    decimal TotalAmount,
    DateTimeOffset IssuedAt);

public sealed record ReceiptListFilter(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = 20);
