using LibraryManagement.Application.Common.Options;
using LibraryManagement.Application.Features.Loans.DTOs;
using LibraryManagement.Application.Features.Loans.Interfaces;
using LibraryManagement.Application.Features.Loans.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Fines.Enums;
using LibraryManagement.Domain.Fines.Rules;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Domain.Loans.Enums;
using LibraryManagement.Domain.Loans.Rules;
using LibraryManagement.Domain.Reservations.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.Infrastructure.Loans;

public sealed class LoanService : ILoanService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;
    private readonly LibraryPolicyOptions _policy;

    public LoanService(
        ApplicationDbContext dbContext,
        IClock clock,
        IAuditLogger auditLogger,
        IOptions<LibraryPolicyOptions> policy)
    {
        _dbContext = dbContext;
        _clock = clock;
        _auditLogger = auditLogger;
        _policy = policy.Value;
    }

    public async Task<Result<PagedResponse<LoanSummaryResponse>>> GetLoansAsync(
        LoanListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = new PagedRequest(filter.Page, filter.PageSize).Normalize();
        var now = _clock.UtcNow;

        var query = _dbContext.Loans.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
        {
            query = query.Where(l => l.Status == filter.Status.Value);
        }

        if (filter.MemberId.HasValue)
        {
            query = query.Where(l => l.MemberId == filter.MemberId.Value);
        }

        if (filter.BookCopyId.HasValue)
        {
            query = query.Where(l => l.BookCopyId == filter.BookCopyId.Value);
        }

        if (filter.BookId.HasValue)
        {
            query = query.Where(l => _dbContext.BookCopies.Any(c => c.Id == l.BookCopyId && c.BookId == filter.BookId.Value));
        }

        if (filter.OverdueOnly == true)
        {
            query = query.Where(l => l.Status == LoanStatus.Active && l.DueAt < now);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(l => l.CheckedOutAt)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Join(_dbContext.Members.AsNoTracking(), l => l.MemberId, m => m.Id, (l, m) => new { l, m })
            .Join(_dbContext.BookCopies.AsNoTracking(), x => x.l.BookCopyId, c => c.Id, (x, c) => new { x.l, x.m, c })
            .Join(_dbContext.Books.AsNoTracking(), x => x.c.BookId, b => b.Id, (x, b) => new LoanSummaryResponse(
                x.l.Id, x.l.LoanNumber, x.m.Id, x.m.FullName, x.m.CardNumber,
                b.Id, b.Title, x.c.Id, x.c.Barcode, x.l.Status,
                x.l.CheckedOutAt, x.l.DueAt, x.l.ReturnedAt, x.l.RenewalCount,
                x.l.Currency, x.l.TotalFine, x.l.Status == LoanStatus.Active && x.l.DueAt < now))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResponse<LoanSummaryResponse>(items, page.Page, page.PageSize, total));
    }

    public async Task<Result<LoanDetailResponse>> GetLoanByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var detail = await BuildDetailAsync(id, cancellationToken);
        return detail is null
            ? Result.Failure<LoanDetailResponse>(Error.NotFound("loan_not_found", $"Loan '{id}' was not found."))
            : Result.Success(detail);
    }

    public async Task<Result<LoanDetailResponse>> CheckoutAsync(
        CheckoutLoanRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = LoanRequestValidator.ValidateCheckout(request);
        if (validationError is not null)
        {
            return Result.Failure<LoanDetailResponse>(validationError);
        }

        return await ExecuteCheckoutAsync(
            request.MemberId,
            request.BookCopyId,
            reservationId: null,
            request.Condition,
            request.LoanDays ?? _policy.DefaultLoanDays,
            request.Notes,
            actorUserId,
            correlationId,
            cancellationToken);
    }

    public async Task<Result<LoanDetailResponse>> CheckoutFromReservationAsync(
        Guid reservationId,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _dbContext.BookReservations.FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);
        if (reservation is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("reservation_not_found", $"Reservation '{reservationId}' was not found."));
        }

        if (reservation.Status != ReservationStatus.ReadyForPickup || !reservation.AssignedCopyId.HasValue)
        {
            return Result.Failure<LoanDetailResponse>(
                Error.Conflict("reservation_not_ready", $"Only ReadyForPickup reservations with an assigned copy can be checked out (current: {reservation.Status})."));
        }

        var copy = await _dbContext.BookCopies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == reservation.AssignedCopyId.Value, cancellationToken);
        if (copy is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("copy_not_found", "Assigned book copy was not found."));
        }

        return await ExecuteCheckoutAsync(
            reservation.MemberId,
            copy.Id,
            reservation.Id,
            copy.Condition,
            _policy.DefaultLoanDays,
            $"Checked out from reservation {reservation.Id}",
            actorUserId,
            correlationId,
            cancellationToken);
    }

    private async Task<Result<LoanDetailResponse>> ExecuteCheckoutAsync(
        Guid memberId,
        Guid bookCopyId,
        Guid? reservationId,
        CopyCondition condition,
        int loanDays,
        string? notes,
        Guid actorUserId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var member = await _dbContext.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, cancellationToken);
        if (member is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("member_not_found", $"Member '{memberId}' was not found."));
        }

        if (!member.CanBorrowOn(now))
        {
            return Result.Failure<LoanDetailResponse>(
                Error.Conflict("member_not_eligible", "Member account is inactive or membership has expired."));
        }

        var activeLoanCount = await _dbContext.Loans.CountAsync(
            l => l.MemberId == memberId && (l.Status == LoanStatus.Active || l.Status == LoanStatus.Disputed),
            cancellationToken);

        var maxAllowed = member.GetMaxActiveLoans(_policy.MaxActiveLoansPerMember);
        if (activeLoanCount >= maxAllowed)
        {
            return Result.Failure<LoanDetailResponse>(
                Error.Conflict("loan_limit_reached", $"Member has reached the maximum limit of {maxAllowed} active loans."));
        }

        var copy = await _dbContext.BookCopies
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.Id == bookCopyId, cancellationToken);

        if (copy is null || copy.Book is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("copy_not_found", $"Book copy '{bookCopyId}' was not found."));
        }

        if (copy.Book.Format == BookFormat.Reference)
        {
            return Result.Failure<LoanDetailResponse>(
                Error.Conflict("reference_book_non_circulating", "Reference books are for in-library use only and cannot be checked out."));
        }

        var isExpectedReservedCopy = reservationId.HasValue && copy.Status == CopyStatus.Reserved;
        if (copy.Status != CopyStatus.Available && !isExpectedReservedCopy)
        {
            return Result.Failure<LoanDetailResponse>(
                Error.Conflict("copy_not_available", $"Copy '{copy.Barcode}' is currently {copy.Status} and cannot be checked out."));
        }

        var loanNumber = GenerateLoanNumber(now);
        var (loan, checkoutCheck) = Loan.CreateCheckout(
            loanNumber,
            member.Id,
            copy.Id,
            reservationId,
            copy.Book.ReplacementCost,
            _policy.Currency,
            loanDays,
            condition,
            notes,
            actorUserId,
            now);

        copy.SetStatus(CopyStatus.Loaned);
        copy.SetCondition(condition);

        if (reservationId.HasValue)
        {
            var reservation = await _dbContext.BookReservations.FirstAsync(r => r.Id == reservationId.Value, cancellationToken);
            var fulfillResult = reservation.Fulfill(now);
            if (fulfillResult.IsFailure)
            {
                return Result.Failure<LoanDetailResponse>(fulfillResult.Error);
            }
        }

        _dbContext.Loans.Add(loan);
        _dbContext.ConditionChecks.Add(checkoutCheck);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            return Result.Failure<LoanDetailResponse>(
                Error.Conflict("copy_already_loaned", $"Copy '{copy.Barcode}' already has an active loan."));
        }

        await _auditLogger.LogAsync(actorUserId, "loan.checked_out", "Loan", loan.Id.ToString(), correlationId, new { loan.LoanNumber, copy.Barcode, member.CardNumber }, cancellationToken);
        return Result.Success((await BuildDetailAsync(loan.Id, cancellationToken))!);
    }

    public async Task<Result<LoanDetailResponse>> RenewAsync(
        Guid id,
        RenewLoanRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var loan = await _dbContext.Loans.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("loan_not_found", $"Loan '{id}' was not found."));
        }

        var copy = await _dbContext.BookCopies.AsNoTracking().FirstAsync(c => c.Id == loan.BookCopyId, cancellationToken);
        var hasWaitingReservations = await _dbContext.BookReservations.AnyAsync(
            r => r.BookId == copy.BookId &&
                 r.MemberId != loan.MemberId &&
                 r.Status == ReservationStatus.Pending,
            cancellationToken);

        var extensionDays = request.AdditionalDays ?? _policy.DefaultRenewalDays;
        var renewResult = loan.Renew(extensionDays, _policy.MaxRenewals, hasWaitingReservations, _clock.UtcNow);
        if (renewResult.IsFailure)
        {
            return Result.Failure<LoanDetailResponse>(renewResult.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "loan.renewed", "Loan", loan.Id.ToString(), correlationId, new { loan.RenewalCount, loan.DueAt }, cancellationToken);

        return Result.Success((await BuildDetailAsync(loan.Id, cancellationToken))!);
    }

    public async Task<Result<LoanDetailResponse>> ReturnAsync(
        Guid id,
        ReturnLoanRequest request,
        Guid actorUserId,
        bool canApplyDiscount,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = LoanRequestValidator.ValidateReturn(request);
        if (validationError is not null)
        {
            return Result.Failure<LoanDetailResponse>(validationError);
        }

        if (request.Discount > 0m && !canApplyDiscount)
        {
            return Result.Failure<LoanDetailResponse>(
                Error.Forbidden("discount_forbidden", "Only Librarians and Admins may apply fine discounts or waivers."));
        }

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var loan = await _dbContext.Loans.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("loan_not_found", $"Loan '{id}' was not found."));
        }

        var policy = new FinePolicy(
            _policy.GracePeriodDays,
            _policy.DailyLateFee,
            _policy.MaxLateFeeMultiplierOfReplacement,
            _policy.TaxRatePercent);

        var returnResult = loan.RecordReturn(
            request.Condition,
            request.Notes,
            request.DamageFee,
            request.Discount,
            policy,
            actorUserId,
            _clock.UtcNow);

        if (returnResult.IsFailure)
        {
            return Result.Failure<LoanDetailResponse>(returnResult.Error);
        }

        var copy = await _dbContext.BookCopies.FirstAsync(c => c.Id == loan.BookCopyId, cancellationToken);
        copy.SetCondition(request.Condition);
        copy.SetStatus(request.Condition == CopyCondition.Damaged ? CopyStatus.InRepair : CopyStatus.Available);

        _dbContext.ConditionChecks.Add(returnResult.Value);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        await _auditLogger.LogAsync(actorUserId, "loan.returned", "Loan", loan.Id.ToString(), correlationId, new { loan.TotalFine, request.Condition }, cancellationToken);
        return Result.Success((await BuildDetailAsync(loan.Id, cancellationToken))!);
    }

    public async Task<Result<LoanDetailResponse>> MarkLostAsync(
        Guid id,
        MarkLoanLostRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var loan = await _dbContext.Loans.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("loan_not_found", $"Loan '{id}' was not found."));
        }

        var lostResult = loan.MarkLost(request.CustomFee, request.Discount, _policy.TaxRatePercent, _clock.UtcNow);
        if (lostResult.IsFailure)
        {
            return Result.Failure<LoanDetailResponse>(lostResult.Error);
        }

        var copy = await _dbContext.BookCopies.FirstAsync(c => c.Id == loan.BookCopyId, cancellationToken);
        copy.SetStatus(CopyStatus.Lost);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "loan.marked_lost", "Loan", loan.Id.ToString(), correlationId, new { loan.TotalFine }, cancellationToken);
        return Result.Success((await BuildDetailAsync(loan.Id, cancellationToken))!);
    }

    public async Task<Result<LoanDetailResponse>> MarkDisputedAsync(
        Guid id,
        DisputeLoanRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var loan = await _dbContext.Loans.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("loan_not_found", $"Loan '{id}' was not found."));
        }

        var result = loan.MarkDisputed(request.Notes, _clock.UtcNow);
        if (result.IsFailure)
        {
            return Result.Failure<LoanDetailResponse>(result.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "loan.disputed", "Loan", loan.Id.ToString(), correlationId, new { request.Notes }, cancellationToken);
        return Result.Success((await BuildDetailAsync(loan.Id, cancellationToken))!);
    }

    public async Task<Result<LoanDetailResponse>> CloseAsync(
        Guid id,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var loan = await _dbContext.Loans.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<LoanDetailResponse>(Error.NotFound("loan_not_found", $"Loan '{id}' was not found."));
        }

        var grossPaid = await _dbContext.Payments
            .Where(p => p.LoanId == id && p.Status == PaymentStatus.Completed)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var totalRefunded = await _dbContext.Refunds
            .Where(r => r.LoanId == id)
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;

        var balance = FineBalanceCalculator.Calculate(loan.TotalFine, grossPaid, totalRefunded);
        var closeResult = loan.Close(balance.OutstandingBalance, _clock.UtcNow);
        if (closeResult.IsFailure)
        {
            return Result.Failure<LoanDetailResponse>(closeResult.Error);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "loan.closed", "Loan", loan.Id.ToString(), correlationId, new { balance.TotalFine, balance.NetPaid }, cancellationToken);
        return Result.Success((await BuildDetailAsync(loan.Id, cancellationToken))!);
    }

    private async Task<LoanDetailResponse?> BuildDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var loan = await _dbContext.Loans
            .AsNoTracking()
            .Include(l => l.ConditionChecks)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (loan is null)
        {
            return null;
        }

        var member = await _dbContext.Members.AsNoTracking().FirstAsync(m => m.Id == loan.MemberId, cancellationToken);
        var copy = await _dbContext.BookCopies.AsNoTracking().Include(c => c.Book).FirstAsync(c => c.Id == loan.BookCopyId, cancellationToken);

        var grossPaid = await _dbContext.Payments
            .Where(p => p.LoanId == id && p.Status == PaymentStatus.Completed)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var totalRefunded = await _dbContext.Refunds
            .Where(r => r.LoanId == id)
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;

        var balance = FineBalanceCalculator.Calculate(loan.TotalFine, grossPaid, totalRefunded);

        var checks = loan.ConditionChecks
            .OrderBy(c => c.RecordedAt)
            .Select(c => new ConditionCheckResponse(c.Id, c.Type, c.Condition, c.Notes, c.RecordedByUserId, c.RecordedAt))
            .ToList();

        return new LoanDetailResponse(
            loan.Id, loan.LoanNumber, loan.ReservationId,
            member.Id, member.FullName, member.CardNumber,
            copy.BookId, copy.Book?.Title ?? string.Empty, copy.Book?.Isbn ?? string.Empty,
            copy.Id, copy.Barcode, loan.Status,
            loan.CheckedOutAt, loan.DueAt, loan.ReturnedAt, loan.RenewalCount,
            loan.Currency, loan.ReplacementCostSnapshot, loan.LateDaysCharged,
            loan.LateFee, loan.DamageOrLossFee, loan.Discount, loan.TaxAmount,
            loan.TotalFine, balance.NetPaid, balance.OutstandingBalance, loan.Notes, checks);
    }

    private static string GenerateLoanNumber(DateTimeOffset now) =>
        $"LN-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
