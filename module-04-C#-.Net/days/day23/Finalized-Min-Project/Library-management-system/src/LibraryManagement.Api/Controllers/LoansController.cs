using LibraryManagement.Api.Extensions;
using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.Application.Features.Fines.Interfaces;
using LibraryManagement.Application.Features.Loans.DTOs;
using LibraryManagement.Application.Features.Loans.Interfaces;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/v1/loans")]
public sealed class LoansController : ControllerBase
{
    private readonly ILoanService _loanService;
    private readonly IFineBillingService _billingService;
    private readonly ICurrentUserService _currentUserService;

    public LoansController(
        ILoanService loanService,
        IFineBillingService billingService,
        ICurrentUserService currentUserService)
    {
        _loanService = loanService;
        _billingService = billingService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<LoanSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] LoanListFilter filter, CancellationToken cancellationToken)
    {
        var result = await _loanService.GetLoansAsync(filter, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _loanService.GetLoanByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    /// <summary>Check out a physical book copy directly to a library member.</summary>
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Checkout([FromBody] CheckoutLoanRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _loanService.CheckoutAsync(request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    /// <summary>Convert a ReadyForPickup reservation into an active loan.</summary>
    [HttpPost("from-reservation/{reservationId:guid}")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CheckoutFromReservation(Guid reservationId, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _loanService.CheckoutFromReservationAsync(reservationId, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("{id:guid}/renew")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Renew(Guid id, [FromBody] RenewLoanRequest? request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _loanService.RenewAsync(id, request ?? new RenewLoanRequest(), _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("{id:guid}/return")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Return(Guid id, [FromBody] ReturnLoanRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var canApplyDiscount = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Librarian);
        var result = await _loanService.ReturnAsync(id, request, _currentUserService.UserId.Value, canApplyDiscount, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("{id:guid}/lost")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Librarian}")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkLost(Guid id, [FromBody] MarkLoanLostRequest? request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _loanService.MarkLostAsync(id, request ?? new MarkLoanLostRequest(), _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("{id:guid}/dispute")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Librarian}")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Dispute(Guid id, [FromBody] DisputeLoanRequest? request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _loanService.MarkDisputedAsync(id, request ?? new DisputeLoanRequest(), _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("{id:guid}/close")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _loanService.CloseAsync(id, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    /// <summary>Record a fine payment against a loan.</summary>
    [HttpPost("{id:guid}/payments")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _billingService.RecordPaymentAsync(id, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetPayments), new { id }, result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    /// <summary>Record an append-only refund against a completed payment (Librarian or Admin only).</summary>
    [HttpPost("{id:guid}/payments/{paymentId:guid}/refunds")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Librarian}")]
    [ProducesResponseType(typeof(RefundResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordRefund(Guid id, Guid paymentId, [FromBody] RecordRefundRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _billingService.RecordRefundAsync(id, paymentId, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetPayments), new { id }, result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    /// <summary>List payment and refund history with net balance for a loan.</summary>
    [HttpGet("{id:guid}/payments")]
    [ProducesResponseType(typeof(LoanPaymentHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPayments(Guid id, CancellationToken cancellationToken)
    {
        var result = await _billingService.GetLoanPaymentsAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("{id:guid}/receipt")]
    [ProducesResponseType(typeof(ReceiptResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> IssueReceipt(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _billingService.IssueReceiptAsync(id, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/receipts/{result.Value.Id}", result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }
}
