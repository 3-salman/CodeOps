using LibraryManagement.Api.Extensions;
using LibraryManagement.Application.Features.Reporting.DTOs;
using LibraryManagement.Application.Features.Reporting.Interfaces;
using LibraryManagement.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Librarian}")]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(SummaryReportResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var result = await _reportService.GetSummaryAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpGet("fine-revenue")]
    [ProducesResponseType(typeof(FineRevenueReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> FineRevenue([FromQuery] DateRangeQuery query, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetFineRevenueAsync(query, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpGet("utilization")]
    [ProducesResponseType(typeof(UtilizationReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Utilization([FromQuery] DateRangeQuery query, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetUtilizationAsync(query, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }
}
