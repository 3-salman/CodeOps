using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.Application.Features.Fines.Interfaces;
using LibraryManagement.Application.Features.Fines.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Fines.Entities;
using LibraryManagement.Domain.Fines.Enums;
using LibraryManagement.Domain.Fines.Rules;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Fines;

public sealed class FineBillingService : IFineBillingService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;

    public FineBillingService(ApplicationDbContext dbContext, IClock clock, IAuditLogger auditLogger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _auditLogger = auditLogger;
    }

    public async Task<Result<PaymentResponse>> RecordPaymentAsync(
        Guid loanId,
        RecordPaymentRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = FineRequestValidator.ValidatePayment(request);
        if (validationError is not null)
        {
            return Result.Failure<PaymentResponse>(validationError);
        }

        var loan = await _dbContext.Loans.AsNoTracking().FirstOrDefaultAsync(l => l.Id == loanId, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<PaymentResponse>(Error.NotFound("loan_not_found", $"Loan '{loanId}' was not found."));
        }

        if (loan.TotalFine <= 0m)
        {
            return Result.Failure<PaymentResponse>(Error.Conflict("no_fine_due", "This loan does not have any fine balance due."));
        }

        var grossPaid = await _dbContext.Payments
            .Where(p => p.LoanId == loanId && p.Status == PaymentStatus.Completed)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var totalRefunded = await _dbContext.Refunds
            .Where(r => r.LoanId == loanId)
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;

        var balance = FineBalanceCalculator.Calculate(loan.TotalFine, grossPaid, totalRefunded);
        if (request.Amount > balance.OutstandingBalance)
        {
            return Result.Failure<PaymentResponse>(
                Error.Conflict("overpayment_not_allowed", $"Payment of {request.Amount:0.00} exceeds outstanding balance of {balance.OutstandingBalance:0.00} {loan.Currency}."));
        }

        var payment = Payment.Create(
            loanId, request.Amount, loan.Currency, request.Method, request.Reference,
            PaymentStatus.Completed, _clock.UtcNow, actorUserId, request.Notes);

        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogger.LogAsync(actorUserId, "payment.recorded", "Payment", payment.Id.ToString(), correlationId, new { loanId, payment.Amount, payment.Method }, cancellationToken);

        return Result.Success(new PaymentResponse(
            payment.Id, payment.LoanId, payment.Amount, 0m, payment.Currency,
            payment.Method, payment.Reference, payment.Status, payment.PaidAt,
            payment.RecordedByUserId, payment.Notes, []));
    }

    public async Task<Result<RefundResponse>> RecordRefundAsync(
        Guid loanId,
        Guid paymentId,
        RecordRefundRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = FineRequestValidator.ValidateRefund(request);
        if (validationError is not null)
        {
            return Result.Failure<RefundResponse>(validationError);
        }

        var payment = await _dbContext.Payments
            .Include(p => p.Refunds)
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.LoanId == loanId, cancellationToken);

        if (payment is null)
        {
            return Result.Failure<RefundResponse>(Error.NotFound("payment_not_found", $"Payment '{paymentId}' for loan '{loanId}' was not found."));
        }

        if (payment.Status != PaymentStatus.Completed)
        {
            return Result.Failure<RefundResponse>(Error.Conflict("payment_not_completed", "Only Completed payments can be refunded."));
        }

        var alreadyRefunded = payment.Refunds.Sum(r => r.Amount);
        var remaining = FineBalanceCalculator.CalculateRemainingRefundable(payment.Amount, alreadyRefunded);
        if (request.Amount > remaining)
        {
            return Result.Failure<RefundResponse>(
                Error.Conflict("refund_exceeds_payment", $"Refund amount {request.Amount:0.00} exceeds remaining refundable amount {remaining:0.00} {payment.Currency}."));
        }

        var refund = Refund.Create(
            payment.Id, loanId, request.Amount, payment.Currency,
            request.Reason, request.Reference, _clock.UtcNow, actorUserId);

        _dbContext.Refunds.Add(refund);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogger.LogAsync(actorUserId, "refund.recorded", "Refund", refund.Id.ToString(), correlationId, new { loanId, paymentId, refund.Amount }, cancellationToken);

        return Result.Success(new RefundResponse(
            refund.Id, refund.PaymentId, refund.LoanId, refund.Amount,
            refund.Currency, refund.Reason, refund.Reference, refund.RefundedAt, refund.RecordedByUserId));
    }

    public async Task<Result<LoanPaymentHistoryResponse>> GetLoanPaymentsAsync(
        Guid loanId,
        CancellationToken cancellationToken = default)
    {
        var loan = await _dbContext.Loans.AsNoTracking().FirstOrDefaultAsync(l => l.Id == loanId, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<LoanPaymentHistoryResponse>(Error.NotFound("loan_not_found", $"Loan '{loanId}' was not found."));
        }

        var payments = await _dbContext.Payments
            .AsNoTracking()
            .Include(p => p.Refunds)
            .Where(p => p.LoanId == loanId)
            .OrderBy(p => p.PaidAt)
            .ToListAsync(cancellationToken);

        var paymentResponses = payments
            .Select(p => new PaymentResponse(
                p.Id, p.LoanId, p.Amount, p.Refunds.Sum(r => r.Amount), p.Currency,
                p.Method, p.Reference, p.Status, p.PaidAt, p.RecordedByUserId, p.Notes,
                p.Refunds.OrderBy(r => r.RefundedAt).Select(r => new RefundResponse(
                    r.Id, r.PaymentId, r.LoanId, r.Amount, r.Currency, r.Reason,
                    r.Reference, r.RefundedAt, r.RecordedByUserId)).ToList()))
            .ToList();

        var grossPaid = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
        var totalRefunded = payments.SelectMany(p => p.Refunds).Sum(r => r.Amount);
        var balance = FineBalanceCalculator.Calculate(loan.TotalFine, grossPaid, totalRefunded);

        return Result.Success(new LoanPaymentHistoryResponse(
            loan.Id, loan.LoanNumber, loan.Currency,
            balance.TotalFine, balance.GrossPaid, balance.TotalRefunded,
            balance.NetPaid, balance.OutstandingBalance, paymentResponses));
    }

    public async Task<Result<ReceiptResponse>> IssueReceiptAsync(
        Guid loanId,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var loan = await _dbContext.Loans.AsNoTracking().FirstOrDefaultAsync(l => l.Id == loanId, cancellationToken);
        if (loan is null)
        {
            return Result.Failure<ReceiptResponse>(Error.NotFound("loan_not_found", $"Loan '{loanId}' was not found."));
        }

        var existing = await _dbContext.Receipts.AsNoTracking().FirstOrDefaultAsync(r => r.LoanId == loanId, cancellationToken);
        if (existing is not null)
        {
            return Result.Failure<ReceiptResponse>(Error.Conflict("receipt_already_issued", $"Receipt '{existing.ReceiptNumber}' has already been issued for this loan."));
        }

        var now = _clock.UtcNow;
        var receiptNumber = $"RCP-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var receiptResult = Receipt.IssueForLoan(loan, receiptNumber, now);
        if (receiptResult.IsFailure)
        {
            return Result.Failure<ReceiptResponse>(receiptResult.Error);
        }

        _dbContext.Receipts.Add(receiptResult.Value);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<ReceiptResponse>(Error.Conflict("receipt_already_issued", "A receipt has already been issued for this loan."));
        }

        await _auditLogger.LogAsync(actorUserId, "receipt.issued", "Receipt", receiptResult.Value.Id.ToString(), correlationId, new { loanId, receiptNumber }, cancellationToken);
        return Result.Success((await BuildReceiptResponseAsync(receiptResult.Value.Id, cancellationToken))!);
    }

    public async Task<Result<PagedResponse<ReceiptResponse>>> GetReceiptsAsync(
        ReceiptListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = new PagedRequest(filter.Page, filter.PageSize).Normalize();

        var query = _dbContext.Receipts.AsNoTracking().AsQueryable();
        if (filter.From.HasValue)
        {
            query = query.Where(r => r.IssuedAt >= filter.From.Value.ToUniversalTime());
        }
        if (filter.To.HasValue)
        {
            query = query.Where(r => r.IssuedAt <= filter.To.Value.ToUniversalTime());
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.IssuedAt)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Join(_dbContext.Loans.AsNoTracking(), r => r.LoanId, l => l.Id, (r, l) => new { r, l })
            .Join(_dbContext.Members.AsNoTracking(), x => x.l.MemberId, m => m.Id, (x, m) => new { x.r, x.l, m })
            .Join(_dbContext.BookCopies.AsNoTracking(), x => x.l.BookCopyId, c => c.Id, (x, c) => new { x.r, x.l, x.m, c })
            .Join(_dbContext.Books.AsNoTracking(), x => x.c.BookId, b => b.Id, (x, b) => new ReceiptResponse(
                x.r.Id, x.r.LoanId, x.l.LoanNumber, x.r.ReceiptNumber, x.m.FullName, b.Title,
                x.r.Currency, x.r.LateFee, x.r.DamageOrLossFee, x.r.Discount, x.r.TaxAmount,
                x.r.TotalAmount, x.r.IssuedAt))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResponse<ReceiptResponse>(items, page.Page, page.PageSize, total));
    }

    public async Task<Result<ReceiptResponse>> GetReceiptByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var response = await BuildReceiptResponseAsync(id, cancellationToken);
        return response is null
            ? Result.Failure<ReceiptResponse>(Error.NotFound("receipt_not_found", $"Receipt '{id}' was not found."))
            : Result.Success(response);
    }

    private async Task<ReceiptResponse?> BuildReceiptResponseAsync(Guid id, CancellationToken cancellationToken)
    {
        var r = await _dbContext.Receipts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (r is null)
        {
            return null;
        }

        var loan = await _dbContext.Loans.AsNoTracking().FirstAsync(l => l.Id == r.LoanId, cancellationToken);
        var member = await _dbContext.Members.AsNoTracking().FirstAsync(m => m.Id == loan.MemberId, cancellationToken);
        var copy = await _dbContext.BookCopies.AsNoTracking().Include(c => c.Book).FirstAsync(c => c.Id == loan.BookCopyId, cancellationToken);

        return new ReceiptResponse(
            r.Id, r.LoanId, loan.LoanNumber, r.ReceiptNumber, member.FullName,
            copy.Book?.Title ?? string.Empty, r.Currency, r.LateFee,
            r.DamageOrLossFee, r.Discount, r.TaxAmount, r.TotalAmount, r.IssuedAt);
    }
}
