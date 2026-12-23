using LibraryManagement.Api.Extensions;
using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.Application.Features.Fines.Interfaces;
using LibraryManagement.BuildingBlocks.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/v1/receipts")]
public sealed class ReceiptsController : ControllerBase
{
    private readonly IFineBillingService _billingService;

    public ReceiptsController(IFineBillingService billingService)
    {
        _billingService = billingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ReceiptResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ReceiptListFilter filter, CancellationToken cancellationToken)
    {
        var result = await _billingService.GetReceiptsAsync(filter, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _billingService.GetReceiptByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }
}
