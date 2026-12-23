using LibraryManagement.Api.Extensions;
using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Catalog.Interfaces;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/v1/copies")]
public sealed class BookCopiesController : ControllerBase
{
    private readonly IBookCopyService _copyService;
    private readonly ICurrentUserService _currentUserService;

    public BookCopiesController(IBookCopyService copyService, ICurrentUserService currentUserService)
    {
        _copyService = copyService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BookCopyResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] BookCopyListFilter filter, CancellationToken cancellationToken)
    {
        var result = await _copyService.GetCopiesAsync(filter, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookCopyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _copyService.GetCopyByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookCopyResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateBookCopyRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _copyService.CreateCopyAsync(request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(BookCopyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookCopyRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _copyService.UpdateCopyAsync(id, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(BookCopyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateCopyStatusRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _copyService.UpdateCopyStatusAsync(id, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }
}
