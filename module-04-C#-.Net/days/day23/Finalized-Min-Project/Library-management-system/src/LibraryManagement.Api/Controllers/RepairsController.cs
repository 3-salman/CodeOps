using LibraryManagement.Api.Extensions;
using LibraryManagement.Application.Features.Maintenance.DTOs;
using LibraryManagement.Application.Features.Maintenance.Interfaces;
using LibraryManagement.BuildingBlocks.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class RepairsController : ControllerBase
{
    private readonly ICopyRepairService _repairService;
    private readonly ICurrentUserService _currentUserService;

    public RepairsController(ICopyRepairService repairService, ICurrentUserService currentUserService)
    {
        _repairService = repairService;
        _currentUserService = currentUserService;
    }

    [HttpGet("copies/{copyId:guid}/repairs")]
    [ProducesResponseType(typeof(IReadOnlyList<CopyRepairResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCopy(Guid copyId, CancellationToken cancellationToken)
    {
        var result = await _repairService.GetByCopyAsync(copyId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost("copies/{copyId:guid}/repairs")]
    [ProducesResponseType(typeof(CopyRepairResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(Guid copyId, [FromBody] CreateCopyRepairRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _repairService.CreateAsync(copyId, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/copies/{copyId}/repairs", result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPatch("repairs/{id:guid}/status")]
    [ProducesResponseType(typeof(CopyRepairResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateRepairStatusRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _repairService.UpdateStatusAsync(id, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }
}
