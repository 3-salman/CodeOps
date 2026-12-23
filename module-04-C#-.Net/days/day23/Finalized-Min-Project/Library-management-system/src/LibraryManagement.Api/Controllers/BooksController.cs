using LibraryManagement.Api.Extensions;
using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Catalog.Interfaces;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/v1/books")]
public sealed class BooksController : ControllerBase
{
    private readonly IBookService _bookService;
    private readonly ICurrentUserService _currentUserService;

    public BooksController(IBookService bookService, ICurrentUserService currentUserService)
    {
        _bookService = bookService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BookResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] BookListFilter filter, CancellationToken cancellationToken)
    {
        var result = await _bookService.GetBooksAsync(filter, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookService.GetBookByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateBookRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _bookService.CreateBookAsync(request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : result.Error.ToProblemResult(HttpContext);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(BookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _bookService.UpdateBookAsync(id, request, _currentUserService.UserId.Value, _currentUserService.CorrelationId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.Error.ToProblemResult(HttpContext);
    }
}
