using LibraryManagement.Application.Features.Members.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Members.Interfaces;

public interface IMemberService
{
    Task<Result<PagedResponse<MemberResponse>>> GetMembersAsync(
        MemberListFilter filter,
        CancellationToken cancellationToken = default);

    Task<Result<MemberResponse>> GetMemberByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<MemberResponse>> CreateMemberAsync(
        CreateMemberRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<MemberResponse>> UpdateMemberAsync(
        Guid id,
        UpdateMemberRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<MemberResponse>> UpdateMemberStatusAsync(
        Guid id,
        UpdateMemberStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
