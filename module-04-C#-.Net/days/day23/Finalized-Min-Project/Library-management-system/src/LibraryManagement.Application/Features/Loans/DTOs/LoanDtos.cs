using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Loans.Enums;

namespace LibraryManagement.Application.Features.Loans.DTOs;

public sealed record ConditionCheckResponse(
    Guid Id,
    CheckType Type,
    CopyCondition Condition,
    string? Notes,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt);

public sealed record LoanSummaryResponse(
    Guid Id,
    string LoanNumber,
    Guid MemberId,
    string MemberName,
    string MemberCardNumber,
    Guid BookId,
    string BookTitle,
    Guid BookCopyId,
    string CopyBarcode,
    LoanStatus Status,
    DateTimeOffset CheckedOutAt,
    DateTimeOffset DueAt,
    DateTimeOffset? ReturnedAt,
    int RenewalCount,
    string Currency,
    decimal TotalFine,
    bool IsOverdue);

public sealed record LoanDetailResponse(
    Guid Id,
    string LoanNumber,
    Guid? ReservationId,
    Guid MemberId,
    string MemberName,
    string MemberCardNumber,
    Guid BookId,
    string BookTitle,
    string BookIsbn,
    Guid BookCopyId,
    string CopyBarcode,
    LoanStatus Status,
    DateTimeOffset CheckedOutAt,
    DateTimeOffset DueAt,
    DateTimeOffset? ReturnedAt,
    int RenewalCount,
    string Currency,
    decimal ReplacementCostSnapshot,
    int LateDaysCharged,
    decimal LateFee,
    decimal DamageOrLossFee,
    decimal Discount,
    decimal TaxAmount,
    decimal TotalFine,
    decimal NetPaid,
    decimal OutstandingBalance,
    string? Notes,
    IReadOnlyList<ConditionCheckResponse> ConditionChecks);

public sealed record CheckoutLoanRequest(
    Guid MemberId,
    Guid BookCopyId,
    CopyCondition Condition,
    int? LoanDays = null,
    string? Notes = null);

public sealed record RenewLoanRequest(int? AdditionalDays = null);

public sealed record ReturnLoanRequest(
    CopyCondition Condition,
    decimal DamageFee = 0m,
    decimal Discount = 0m,
    string? Notes = null);

public sealed record MarkLoanLostRequest(
    decimal? CustomFee = null,
    decimal Discount = 0m,
    string? Notes = null);

public sealed record DisputeLoanRequest(string? Notes = null);

public sealed record LoanListFilter(
    LoanStatus? Status = null,
    Guid? MemberId = null,
    Guid? BookId = null,
    Guid? BookCopyId = null,
    bool? OverdueOnly = null,
    int Page = 1,
    int PageSize = 20);
