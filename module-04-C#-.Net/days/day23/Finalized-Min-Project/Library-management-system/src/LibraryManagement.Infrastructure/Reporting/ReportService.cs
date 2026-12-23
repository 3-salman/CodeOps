using LibraryManagement.Application.Common.Options;
using LibraryManagement.Application.Features.Reporting.DTOs;
using LibraryManagement.Application.Features.Reporting.Interfaces;
using LibraryManagement.Application.Features.Reporting.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Fines.Enums;
using LibraryManagement.Domain.Fines.Rules;
using LibraryManagement.Domain.Loans.Enums;
using LibraryManagement.Domain.Members.Enums;
using LibraryManagement.Domain.Reporting;
using LibraryManagement.Domain.Reservations.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.Infrastructure.Reporting;

public sealed class ReportService : IReportService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly LibraryPolicyOptions _policy;

    public ReportService(
        ApplicationDbContext dbContext,
        IClock clock,
        IOptions<LibraryPolicyOptions> policy)
    {
        _dbContext = dbContext;
        _clock = clock;
        _policy = policy.Value;
    }

    public async Task<Result<SummaryReportResponse>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        var totalBooks = await _dbContext.Books.CountAsync(cancellationToken);
        var copyStatuses = await _dbContext.BookCopies
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int CountStatus(CopyStatus status) => copyStatuses.FirstOrDefault(s => s.Status == status)?.Count ?? 0;

        var activeMembers = await _dbContext.Members.CountAsync(m => m.Status == MembershipStatus.Active, cancellationToken);
        var activeLoans = await _dbContext.Loans.CountAsync(l => l.Status == LoanStatus.Active, cancellationToken);
        var overdueLoans = await _dbContext.Loans.CountAsync(l => l.Status == LoanStatus.Active && l.DueAt < now, cancellationToken);
        var pendingReservations = await _dbContext.BookReservations.CountAsync(
            r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.ReadyForPickup,
            cancellationToken);

        var totalFines = await _dbContext.Loans.SumAsync(l => (decimal?)l.TotalFine, cancellationToken) ?? 0m;
        var grossPaid = await _dbContext.Payments
            .Where(p => p.Status == PaymentStatus.Completed)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        var totalRefunded = await _dbContext.Refunds.SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
        var outstandingFines = FineBalanceCalculator.Calculate(totalFines, grossPaid, totalRefunded).OutstandingBalance;

        return Result.Success(new SummaryReportResponse(
            totalBooks,
            copyStatuses.Sum(s => s.Count),
            CountStatus(CopyStatus.Available),
            CountStatus(CopyStatus.Loaned),
            CountStatus(CopyStatus.Reserved),
            CountStatus(CopyStatus.InRepair),
            activeMembers,
            activeLoans,
            overdueLoans,
            pendingReservations,
            outstandingFines,
            _policy.Currency));
    }

    public async Task<Result<FineRevenueReportResponse>> GetFineRevenueAsync(
        DateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var from = (query.From ?? now.AddDays(-30)).ToUniversalTime();
        var to = (query.To ?? now).ToUniversalTime();

        var rangeError = ReportRequestValidator.ValidateRange(from, to);
        if (rangeError is not null)
        {
            return Result.Failure<FineRevenueReportResponse>(rangeError);
        }

        var payments = await _dbContext.Payments
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Completed && p.PaidAt >= from && p.PaidAt <= to)
            .Select(p => p.Amount)
            .ToListAsync(cancellationToken);

        var refunds = await _dbContext.Refunds
            .AsNoTracking()
            .Where(r => r.RefundedAt >= from && r.RefundedAt <= to)
            .Select(r => r.Amount)
            .ToListAsync(cancellationToken);

        var totalAssessed = await _dbContext.Loans
            .Where(l => (l.ReturnedAt ?? l.UpdatedAt ?? l.CheckedOutAt) >= from &&
                        (l.ReturnedAt ?? l.UpdatedAt ?? l.CheckedOutAt) <= to)
            .SumAsync(l => (decimal?)l.TotalFine, cancellationToken) ?? 0m;

        var grossCollected = payments.Sum();
        var totalRefunded = refunds.Sum();
        var netRevenue = decimal.Round(grossCollected - totalRefunded, 2, MidpointRounding.AwayFromZero);

        return Result.Success(new FineRevenueReportResponse(
            from, to, _policy.Currency, grossCollected, totalRefunded, netRevenue,
            decimal.Round(totalAssessed, 2, MidpointRounding.AwayFromZero), payments.Count, refunds.Count));
    }

    public async Task<Result<UtilizationReportResponse>> GetUtilizationAsync(
        DateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var from = (query.From ?? now.AddDays(-30)).ToUniversalTime();
        var to = (query.To ?? now).ToUniversalTime();

        var rangeError = ReportRequestValidator.ValidateRange(from, to);
        if (rangeError is not null)
        {
            return Result.Failure<UtilizationReportResponse>(rangeError);
        }

        var books = await _dbContext.Books
            .AsNoTracking()
            .Include(b => b.Copies)
            .OrderBy(b => b.Title)
            .ToListAsync(cancellationToken);

        var loansInWindow = await _dbContext.Loans
            .AsNoTracking()
            .Where(l => l.CheckedOutAt < to && (l.ReturnedAt ?? now) > from)
            .Select(l => new { l.BookCopyId, l.CheckedOutAt, EndAt = l.ReturnedAt ?? now })
            .ToListAsync(cancellationToken);

        var allIntervals = new List<(DateTimeOffset StartAt, DateTimeOffset EndAt)>();
        var items = new List<BookUtilizationItem>(books.Count);

        foreach (var book in books)
        {
            var copyIds = book.Copies.Select(c => c.Id).ToHashSet();
            var bookLoans = loansInWindow
                .Where(l => copyIds.Contains(l.BookCopyId))
                .Select(l => (l.CheckedOutAt, l.EndAt))
                .ToList();

            allIntervals.AddRange(bookLoans);

            var pct = CollectionUtilizationCalculator.CalculateLoanDaysUtilizationPercent(
                from, to, book.Copies.Count, bookLoans);

            items.Add(new BookUtilizationItem(book.Id, book.Title, book.Isbn, book.Copies.Count, bookLoans.Count, pct));
        }

        var totalCopies = books.Sum(b => b.Copies.Count);
        var overallPct = CollectionUtilizationCalculator.CalculateLoanDaysUtilizationPercent(
            from, to, totalCopies, allIntervals);

        return Result.Success(new UtilizationReportResponse(from, to, totalCopies, overallPct, items));
    }
}
