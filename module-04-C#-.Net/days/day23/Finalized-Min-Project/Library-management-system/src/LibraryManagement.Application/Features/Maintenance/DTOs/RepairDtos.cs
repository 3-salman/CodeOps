using LibraryManagement.Domain.Maintenance.Enums;

namespace LibraryManagement.Application.Features.Maintenance.DTOs;

public sealed record CopyRepairResponse(
    Guid Id,
    Guid BookCopyId,
    string CopyBarcode,
    string BookTitle,
    string Description,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal Cost,
    string Currency,
    RepairStatus Status,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateCopyRepairRequest(
    string Description,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal Cost = 0m,
    string? Notes = null);

public sealed record UpdateRepairStatusRequest(RepairStatus Status);
