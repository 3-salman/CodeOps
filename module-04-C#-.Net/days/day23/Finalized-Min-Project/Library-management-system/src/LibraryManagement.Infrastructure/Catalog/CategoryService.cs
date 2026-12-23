using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Catalog.Interfaces;
using LibraryManagement.Application.Features.Catalog.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Catalog;

public sealed class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;

    public CategoryService(ApplicationDbContext dbContext, IClock clock, IAuditLogger auditLogger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _auditLogger = auditLogger;
    }

    public async Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(
        bool includeInactive = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Categories.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        var items = await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Description, c.IsActive, c.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CategoryResponse>>(items);
    }

    public async Task<Result<CategoryResponse>> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return category is null
            ? Result.Failure<CategoryResponse>(Error.NotFound("category_not_found", $"Category '{id}' was not found."))
            : Result.Success(new CategoryResponse(category.Id, category.Name, category.Description, category.IsActive, category.CreatedAt));
    }

    public async Task<Result<CategoryResponse>> CreateCategoryAsync(
        CreateCategoryRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = CatalogRequestValidator.ValidateCategory(request.Name, request.Description);
        if (validationError is not null)
        {
            return Result.Failure<CategoryResponse>(validationError);
        }

        var trimmedName = request.Name.Trim();
        var exists = await _dbContext.Categories.AnyAsync(c => c.Name.ToLower() == trimmedName.ToLower(), cancellationToken);
        if (exists)
        {
            return Result.Failure<CategoryResponse>(Error.Conflict("category_exists", $"Category '{trimmedName}' already exists."));
        }

        var category = Category.Create(trimmedName, request.Description, _clock.UtcNow);
        _dbContext.Categories.Add(category);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<CategoryResponse>(Error.Conflict("category_exists", $"Category '{trimmedName}' already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "category.created", "Category", category.Id.ToString(), correlationId, new { category.Name }, cancellationToken);
        return Result.Success(new CategoryResponse(category.Id, category.Name, category.Description, category.IsActive, category.CreatedAt));
    }

    public async Task<Result<CategoryResponse>> UpdateCategoryAsync(
        Guid id,
        UpdateCategoryRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = CatalogRequestValidator.ValidateCategory(request.Name, request.Description);
        if (validationError is not null)
        {
            return Result.Failure<CategoryResponse>(validationError);
        }

        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return Result.Failure<CategoryResponse>(Error.NotFound("category_not_found", $"Category '{id}' was not found."));
        }

        var trimmedName = request.Name.Trim();
        var duplicate = await _dbContext.Categories.AnyAsync(
            c => c.Id != id && c.Name.ToLower() == trimmedName.ToLower(), cancellationToken);
        if (duplicate)
        {
            return Result.Failure<CategoryResponse>(Error.Conflict("category_exists", $"Category '{trimmedName}' already exists."));
        }

        category.Update(trimmedName, request.Description, request.IsActive);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<CategoryResponse>(Error.Conflict("category_exists", $"Category '{trimmedName}' already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "category.updated", "Category", category.Id.ToString(), correlationId, new { category.Name, category.IsActive }, cancellationToken);
        return Result.Success(new CategoryResponse(category.Id, category.Name, category.Description, category.IsActive, category.CreatedAt));
    }
}
