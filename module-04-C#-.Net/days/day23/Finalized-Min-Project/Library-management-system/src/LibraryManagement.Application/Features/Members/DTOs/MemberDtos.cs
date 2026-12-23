using LibraryManagement.Domain.Members.Enums;

namespace LibraryManagement.Application.Features.Members.DTOs;

public sealed record MemberResponse(
    Guid Id,
    string CardNumber,
    string FullName,
    string Phone,
    string Email,
    string? Address,
    MembershipTier Tier,
    MembershipStatus Status,
    DateOnly MembershipExpiry,
    DateTimeOffset CreatedAt);

public sealed record CreateMemberRequest(
    string CardNumber,
    string FullName,
    string Phone,
    string Email,
    string? Address,
    MembershipTier Tier,
    DateOnly MembershipExpiry);

public sealed record UpdateMemberRequest(
    string FullName,
    string Phone,
    string Email,
    string? Address,
    MembershipTier Tier,
    DateOnly MembershipExpiry);

public sealed record UpdateMemberStatusRequest(MembershipStatus Status);

public sealed record MemberListFilter(
    string? Search = null,
    MembershipStatus? Status = null,
    MembershipTier? Tier = null,
    int Page = 1,
    int PageSize = 20);
