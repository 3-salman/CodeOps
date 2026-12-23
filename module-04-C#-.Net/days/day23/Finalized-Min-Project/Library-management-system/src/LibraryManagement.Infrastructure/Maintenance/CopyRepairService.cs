using LibraryManagement.Application.Common.Options;
using LibraryManagement.Application.Features.Maintenance.DTOs;
using LibraryManagement.Application.Features.Maintenance.Interfaces;
using LibraryManagement.Application.Features.Maintenance.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Maintenance.Entities;
using LibraryManagement.Domain.Maintenance.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.Infrastructure.Maintenance;

public sealed class CopyRepairService : ICopyRepairService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;
    private readonly LibraryPolicyOptions _policy;

    public CopyRepairService(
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

    public async Task<Result<IReadOnlyList<CopyRepairResponse>>> GetByCopyAsync(
        Guid copyId,
        CancellationToken cancellationToken = default)
    {
        var copy = await _dbContext.BookCopies
            .AsNoTracking()
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.Id == copyId, cancellationToken);

        if (copy is null)
        {
            return Result.Failure<IReadOnlyList<CopyRepairResponse>>(
                Error.NotFound("copy_not_found", $"Book copy '{copyId}' was not found."));
        }

        var items = await _dbContext.CopyRepairRecords
            .AsNoTracking()
            .Where(r => r.BookCopyId == copyId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CopyRepairResponse(
                r.Id, r.BookCopyId, copy.Barcode, copy.Book != null ? copy.Book.Title : string.Empty,
                r.Description, r.StartAt, r.EndAt, r.Cost, r.Currency, r.Status, r.Notes, r.CreatedAt, r.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CopyRepairResponse>>(items);
    }

    public async Task<Result<CopyRepairResponse>> CreateAsync(
        Guid copyId,
        CreateCopyRepairRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = RepairRequestValidator.ValidateCreate(request);
        if (validationError is not null)
        {
            return Result.Failure<CopyRepairResponse>(validationError);
        }

        var copy = await _dbContext.BookCopies
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.Id == copyId, cancellationToken);

        if (copy is null)
        {
            return Result.Failure<CopyRepairResponse>(Error.NotFound("copy_not_found", $"Book copy '{copyId}' was not found."));
        }

        var record = CopyRepairRecord.Create(
            copy.Id, request.Description, request.StartAt, request.EndAt,
            request.Cost, _policy.Currency, request.Notes, _clock.UtcNow);

        _dbContext.CopyRepairRecords.Add(record);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogger.LogAsync(actorUserId, "repair.created", "CopyRepairRecord", record.Id.ToString(), correlationId, new { copy.Barcode, record.Cost }, cancellationToken);

        return Result.Success(new CopyRepairResponse(
            record.Id, record.BookCopyId, copy.Barcode, copy.Book?.Title ?? string.Empty,
            record.Description, record.StartAt, record.EndAt, record.Cost, record.Currency,
            record.Status, record.Notes, record.CreatedAt, record.UpdatedAt));
    }

    public async Task<Result<CopyRepairResponse>> UpdateStatusAsync(
        Guid id,
        UpdateRepairStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.CopyRepairRecords.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (record is null)
        {
            return Result.Failure<CopyRepairResponse>(Error.NotFound("repair_not_found", $"Repair record '{id}' was not found."));
        }

        var transition = record.TransitionTo(request.Status, _clock.UtcNow);
        if (transition.IsFailure)
        {
            return Result.Failure<CopyRepairResponse>(transition.Error);
        }

        var copy = await _dbContext.BookCopies
            .Include(c => c.Book)
            .FirstAsync(c => c.Id == record.BookCopyId, cancellationToken);

        if (request.Status == RepairStatus.InProgress && copy.Status != CopyStatus.Loaned)
        {
            copy.SetStatus(CopyStatus.InRepair);
        }
        else if (request.Status is RepairStatus.Completed or RepairStatus.Cancelled && copy.Status == CopyStatus.InRepair)
        {
            copy.SetStatus(CopyStatus.Available);
            if (request.Status == RepairStatus.Completed && copy.Condition == CopyCondition.Damaged)
            {
                copy.SetCondition(CopyCondition.Good);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "repair.status_updated", "CopyRepairRecord", record.Id.ToString(), correlationId, new { record.Status }, cancellationToken);

        return Result.Success(new CopyRepairResponse(
            record.Id, record.BookCopyId, copy.Barcode, copy.Book?.Title ?? string.Empty,
            record.Description, record.StartAt, record.EndAt, record.Cost, record.Currency,
            record.Status, record.Notes, record.CreatedAt, record.UpdatedAt));
    }
}
