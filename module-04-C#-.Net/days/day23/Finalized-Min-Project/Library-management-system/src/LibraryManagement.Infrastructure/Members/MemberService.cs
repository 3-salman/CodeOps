using LibraryManagement.Application.Features.Members.DTOs;
using LibraryManagement.Application.Features.Members.Interfaces;
using LibraryManagement.Application.Features.Members.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Members.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Members;

public sealed class MemberService : IMemberService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;

    public MemberService(ApplicationDbContext dbContext, IClock clock, IAuditLogger auditLogger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _auditLogger = auditLogger;
    }

    public async Task<Result<PagedResponse<MemberResponse>>> GetMembersAsync(
        MemberListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = new PagedRequest(filter.Page, filter.PageSize).Normalize();

        var query = _dbContext.Members.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(m =>
                m.FullName.ToLower().Contains(term) ||
                m.CardNumber.ToLower().Contains(term) ||
                m.Email.ToLower().Contains(term) ||
                m.Phone.ToLower().Contains(term));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(m => m.Status == filter.Status.Value);
        }

        if (filter.Tier.HasValue)
        {
            query = query.Where(m => m.Tier == filter.Tier.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(m => m.FullName)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Select(m => ToResponse(m))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResponse<MemberResponse>(items, page.Page, page.PageSize, total));
    }

    public async Task<Result<MemberResponse>> GetMemberByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var member = await _dbContext.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        return member is null
            ? Result.Failure<MemberResponse>(Error.NotFound("member_not_found", $"Member '{id}' was not found."))
            : Result.Success(ToResponse(member));
    }

    public async Task<Result<MemberResponse>> CreateMemberAsync(
        CreateMemberRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var validationError = MemberRequestValidator.ValidateCreate(
            request.CardNumber, request.FullName, request.Phone, request.Email, request.Address, request.MembershipExpiry, today);

        if (validationError is not null)
        {
            return Result.Failure<MemberResponse>(validationError);
        }

        var normalizedCard = Member.NormalizeCardNumber(request.CardNumber);
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (await _dbContext.Members.AnyAsync(m => m.CardNumber == normalizedCard, cancellationToken))
        {
            return Result.Failure<MemberResponse>(Error.Conflict("card_number_exists", $"Member card '{normalizedCard}' is already registered."));
        }

        if (await _dbContext.Members.AnyAsync(m => m.Email == normalizedEmail, cancellationToken))
        {
            return Result.Failure<MemberResponse>(Error.Conflict("email_exists", $"A member with email '{normalizedEmail}' already exists."));
        }

        var member = Member.Create(normalizedCard, request.FullName, request.Phone, normalizedEmail, request.Address, request.Tier, request.MembershipExpiry, now);
        _dbContext.Members.Add(member);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<MemberResponse>(Error.Conflict("member_duplicate", "A member with the same card number or email already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "member.created", "Member", member.Id.ToString(), correlationId, new { member.CardNumber, member.Email }, cancellationToken);
        return Result.Success(ToResponse(member));
    }

    public async Task<Result<MemberResponse>> UpdateMemberAsync(
        Guid id,
        UpdateMemberRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        var validationError = MemberRequestValidator.ValidateUpdate(
            request.FullName, request.Phone, request.Email, request.Address, request.MembershipExpiry, today);

        if (validationError is not null)
        {
            return Result.Failure<MemberResponse>(validationError);
        }

        var member = await _dbContext.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (member is null)
        {
            return Result.Failure<MemberResponse>(Error.NotFound("member_not_found", $"Member '{id}' was not found."));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _dbContext.Members.AnyAsync(m => m.Id != id && m.Email == normalizedEmail, cancellationToken))
        {
            return Result.Failure<MemberResponse>(Error.Conflict("email_exists", $"A member with email '{normalizedEmail}' already exists."));
        }

        member.Update(request.FullName, request.Phone, normalizedEmail, request.Address, request.Tier, request.MembershipExpiry);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<MemberResponse>(Error.Conflict("email_exists", $"A member with email '{normalizedEmail}' already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "member.updated", "Member", member.Id.ToString(), correlationId, new { member.Tier, member.MembershipExpiry }, cancellationToken);
        return Result.Success(ToResponse(member));
    }

    public async Task<Result<MemberResponse>> UpdateMemberStatusAsync(
        Guid id,
        UpdateMemberStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var member = await _dbContext.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (member is null)
        {
            return Result.Failure<MemberResponse>(Error.NotFound("member_not_found", $"Member '{id}' was not found."));
        }

        member.SetStatus(request.Status);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogger.LogAsync(actorUserId, "member.status_updated", "Member", member.Id.ToString(), correlationId, new { member.Status }, cancellationToken);
        return Result.Success(ToResponse(member));
    }

    private static MemberResponse ToResponse(Member m) => new(
        m.Id, m.CardNumber, m.FullName, m.Phone, m.Email, m.Address, m.Tier, m.Status, m.MembershipExpiry, m.CreatedAt);
}
