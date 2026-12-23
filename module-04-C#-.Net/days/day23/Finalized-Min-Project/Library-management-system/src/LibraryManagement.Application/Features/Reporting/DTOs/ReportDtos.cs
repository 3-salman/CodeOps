namespace LibraryManagement.Application.Features.Reporting.DTOs;

public sealed record DateRangeQuery(DateTimeOffset? From = null, DateTimeOffset? To = null);

public sealed record SummaryReportResponse(
    int TotalBooks,
    int TotalCopies,
    int AvailableCopies,
    int LoanedCopies,
    int ReservedCopies,
    int InRepairCopies,
    int ActiveMembers,
    int ActiveLoans,
    int OverdueLoans,
    int PendingReservations,
    decimal OutstandingFines,
    string Currency);

public sealed record FineRevenueReportResponse(
    DateTimeOffset From,
    DateTimeOffset To,
    string Currency,
    decimal GrossCollected,
    decimal TotalRefunded,
    decimal NetRevenue,
    decimal TotalFinesAssessed,
    int PaymentCount,
    int RefundCount);

public sealed record BookUtilizationItem(
    Guid BookId,
    string Title,
    string Isbn,
    int TotalCopies,
    int TotalLoansInWindow,
    decimal UtilizationPercent);

public sealed record UtilizationReportResponse(
    DateTimeOffset From,
    DateTimeOffset To,
    int TotalCopies,
    decimal OverallUtilizationPercent,
    IReadOnlyList<BookUtilizationItem> Books);
