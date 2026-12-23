using LibraryManagement.Application.Features.Maintenance.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Maintenance.Interfaces;

public interface ICopyRepairService
{
    Task<Result<IReadOnlyList<CopyRepairResponse>>> GetByCopyAsync(
        Guid copyId,
        CancellationToken cancellationToken = default);

    Task<Result<CopyRepairResponse>> CreateAsync(
        Guid copyId,
        CreateCopyRepairRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<CopyRepairResponse>> UpdateStatusAsync(
        Guid id,
        UpdateRepairStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
