using LibraryManagement.Application.Features.Reporting.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Reporting.Interfaces;

public interface IReportService
{
    Task<Result<SummaryReportResponse>> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<Result<FineRevenueReportResponse>> GetFineRevenueAsync(
        DateRangeQuery query,
        CancellationToken cancellationToken = default);

    Task<Result<UtilizationReportResponse>> GetUtilizationAsync(
        DateRangeQuery query,
        CancellationToken cancellationToken = default);
}
