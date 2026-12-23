using LibraryManagement.Application.Common.Options;
using LibraryManagement.Application.Features.Reservations.DTOs;
using LibraryManagement.Application.Features.Reservations.Interfaces;
using LibraryManagement.Application.Features.Reservations.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Reservations.Entities;
using LibraryManagement.Domain.Reservations.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.Infrastructure.Reservations;

public sealed class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;
    private readonly LibraryPolicyOptions _policy;

    public ReservationService(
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

    public async Task<Result<PagedResponse<ReservationResponse>>> GetReservationsAsync(
        ReservationListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = new PagedRequest(filter.Page, filter.PageSize).Normalize();

        var query = _dbContext.BookReservations.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
        {
            query = query.Where(r => r.Status == filter.Status.Value);
        }

        if (filter.MemberId.HasValue)
        {
            query = query.Where(r => r.MemberId == filter.MemberId.Value);
        }

        if (filter.BookId.HasValue)
        {
            query = query.Where(r => r.BookId == filter.BookId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(r => r.RequestedAt)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Join(_dbContext.Members.AsNoTracking(), r => r.MemberId, m => m.Id, (r, m) => new { r, m })
            .Join(_dbContext.Books.AsNoTracking(), x => x.r.BookId, b => b.Id, (x, b) => new { x.r, x.m, b })
            .GroupJoin(_dbContext.BookCopies.AsNoTracking(), x => x.r.AssignedCopyId, c => c.Id, (x, copies) => new { x.r, x.m, x.b, c = copies.FirstOrDefault() })
            .Select(x => new ReservationResponse(
                x.r.Id, x.r.MemberId, x.m.FullName, x.m.CardNumber,
                x.r.BookId, x.b.Title, x.b.Isbn,
                x.r.AssignedCopyId, x.c != null ? x.c.Barcode : null,
                x.r.Status, x.r.RequestedAt, x.r.ReadyAt, x.r.PickupExpiresAt,
                x.r.Notes, x.r.CancellationReason, x.r.CreatedAt, x.r.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResponse<ReservationResponse>(rows, page.Page, page.PageSize, total));
    }

    public async Task<Result<ReservationResponse>> GetReservationByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var response = await BuildResponseAsync(id, cancellationToken);
        return response is null
            ? Result.Failure<ReservationResponse>(Error.NotFound("reservation_not_found", $"Reservation '{id}' was not found."))
            : Result.Success(response);
    }

    public async Task<Result<ReservationResponse>> CreateReservationAsync(
        CreateReservationRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = ReservationRequestValidator.ValidateCreate(request);
        if (validationError is not null)
        {
            return Result.Failure<ReservationResponse>(validationError);
        }

        var now = _clock.UtcNow;
        var member = await _dbContext.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.MemberId, cancellationToken);
        if (member is null)
        {
            return Result.Failure<ReservationResponse>(Error.NotFound("member_not_found", $"Member '{request.MemberId}' was not found."));
        }

        if (!member.CanBorrowOn(now))
        {
            return Result.Failure<ReservationResponse>(Error.Conflict("member_not_eligible", "Member account is inactive or membership has expired."));
        }

        var book = await _dbContext.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BookId, cancellationToken);
        if (book is null)
        {
            return Result.Failure<ReservationResponse>(Error.NotFound("book_not_found", $"Book '{request.BookId}' was not found."));
        }

        var alreadyActive = await _dbContext.BookReservations.AnyAsync(
            r => r.MemberId == request.MemberId &&
                 r.BookId == request.BookId &&
                 (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.ReadyForPickup),
            cancellationToken);

        if (alreadyActive)
        {
            return Result.Failure<ReservationResponse>(
                Error.Conflict("duplicate_active_reservation", "This member already has an active reservation for the selected book."));
        }

        var reservation = BookReservation.Create(request.MemberId, request.BookId, request.Notes, now);
        _dbContext.BookReservations.Add(reservation);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<ReservationResponse>(
                Error.Conflict("duplicate_active_reservation", "This member already has an active reservation for the selected book."));
        }

        await _auditLogger.LogAsync(actorUserId, "reservation.created", "BookReservation", reservation.Id.ToString(), correlationId, new { reservation.MemberId, reservation.BookId }, cancellationToken);

        return Result.Success((await BuildResponseAsync(reservation.Id, cancellationToken))!);
    }

    public async Task<Result<ReservationResponse>> MarkReadyForPickupAsync(
        Guid id,
        MarkReservationReadyRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var reservation = await _dbContext.BookReservations.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (reservation is null)
        {
            return Result.Failure<ReservationResponse>(Error.NotFound("reservation_not_found", $"Reservation '{id}' was not found."));
        }

        if (reservation.Status != ReservationStatus.Pending)
        {
            return Result.Failure<ReservationResponse>(
                Error.Conflict("invalid_reservation_status", $"Only Pending reservations can be marked ready (current: {reservation.Status})."));
        }

        var copy = request.CopyId.HasValue
            ? await _dbContext.BookCopies.FirstOrDefaultAsync(c => c.Id == request.CopyId.Value && c.BookId == reservation.BookId, cancellationToken)
            : await _dbContext.BookCopies.FirstOrDefaultAsync(c => c.BookId == reservation.BookId && c.Status == CopyStatus.Available, cancellationToken);

        if (copy is null)
        {
            return Result.Failure<ReservationResponse>(Error.Conflict("no_available_copy", "No available physical copy found for this book."));
        }

        if (copy.Status != CopyStatus.Available)
        {
            return Result.Failure<ReservationResponse>(Error.Conflict("copy_not_available", $"Copy '{copy.Barcode}' is currently {copy.Status}."));
        }

        var readyResult = reservation.MarkReadyForPickup(copy.Id, _policy.HoldPickupExpiryHours, _clock.UtcNow);
        if (readyResult.IsFailure)
        {
            return Result.Failure<ReservationResponse>(readyResult.Error);
        }

        copy.SetStatus(CopyStatus.Reserved);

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
            return Result.Failure<ReservationResponse>(Error.Conflict("copy_already_reserved", "The selected copy is already assigned to another reservation."));
        }

        await _auditLogger.LogAsync(actorUserId, "reservation.ready_for_pickup", "BookReservation", reservation.Id.ToString(), correlationId, new { copyId = copy.Id, reservation.PickupExpiresAt }, cancellationToken);

        return Result.Success((await BuildResponseAsync(reservation.Id, cancellationToken))!);
    }

    public async Task<Result<ReservationResponse>> CancelReservationAsync(
        Guid id,
        CancelReservationRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _dbContext.BookReservations.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (reservation is null)
        {
            return Result.Failure<ReservationResponse>(Error.NotFound("reservation_not_found", $"Reservation '{id}' was not found."));
        }

        var assignedCopyId = reservation.AssignedCopyId;
        var result = reservation.Cancel(request.Reason, _clock.UtcNow);
        if (result.IsFailure)
        {
            return Result.Failure<ReservationResponse>(result.Error);
        }

        if (assignedCopyId.HasValue)
        {
            var copy = await _dbContext.BookCopies.FirstOrDefaultAsync(c => c.Id == assignedCopyId.Value, cancellationToken);
            if (copy is not null && copy.Status == CopyStatus.Reserved)
            {
                copy.SetStatus(CopyStatus.Available);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "reservation.cancelled", "BookReservation", reservation.Id.ToString(), correlationId, new { request.Reason }, cancellationToken);

        return Result.Success((await BuildResponseAsync(reservation.Id, cancellationToken))!);
    }

    public async Task<Result<ExpireStaleHoldsResponse>> ExpireStaleHoldsAsync(
        Guid? actorUserId = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var pendingCutoff = now.AddHours(-Math.Max(1, _policy.PendingHoldExpiryHours));

        var staleReservations = await _dbContext.BookReservations
            .Where(r =>
                (r.Status == ReservationStatus.ReadyForPickup && r.PickupExpiresAt != null && r.PickupExpiresAt <= now) ||
                (r.Status == ReservationStatus.Pending && r.RequestedAt <= pendingCutoff))
            .ToListAsync(cancellationToken);

        if (staleReservations.Count == 0)
        {
            return Result.Success(new ExpireStaleHoldsResponse(0, 0));
        }

        var releasedCopyIds = new List<Guid>();
        foreach (var reservation in staleReservations)
        {
            if (reservation.AssignedCopyId.HasValue)
            {
                releasedCopyIds.Add(reservation.AssignedCopyId.Value);
            }
            reservation.Expire(now);
        }

        var releasedCopiesCount = 0;
        if (releasedCopyIds.Count > 0)
        {
            var copies = await _dbContext.BookCopies
                .Where(c => releasedCopyIds.Contains(c.Id) && c.Status == CopyStatus.Reserved)
                .ToListAsync(cancellationToken);

            foreach (var copy in copies)
            {
                copy.SetStatus(CopyStatus.Available);
                releasedCopiesCount++;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogger.LogAsync(actorUserId, "reservation.expired_stale", "BookReservation", "batch", correlationId, new { expiredCount = staleReservations.Count, releasedCopiesCount }, cancellationToken);

        return Result.Success(new ExpireStaleHoldsResponse(staleReservations.Count, releasedCopiesCount));
    }

    private async Task<ReservationResponse?> BuildResponseAsync(Guid id, CancellationToken cancellationToken)
    {
        var r = await _dbContext.BookReservations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (r is null)
        {
            return null;
        }

        var member = await _dbContext.Members.AsNoTracking().FirstAsync(m => m.Id == r.MemberId, cancellationToken);
        var book = await _dbContext.Books.AsNoTracking().FirstAsync(b => b.Id == r.BookId, cancellationToken);
        var copy = r.AssignedCopyId.HasValue
            ? await _dbContext.BookCopies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == r.AssignedCopyId.Value, cancellationToken)
            : null;

        return new ReservationResponse(
            r.Id, r.MemberId, member.FullName, member.CardNumber,
            r.BookId, book.Title, book.Isbn,
            r.AssignedCopyId, copy?.Barcode,
            r.Status, r.RequestedAt, r.ReadyAt, r.PickupExpiresAt,
            r.Notes, r.CancellationReason, r.CreatedAt, r.UpdatedAt);
    }
}
