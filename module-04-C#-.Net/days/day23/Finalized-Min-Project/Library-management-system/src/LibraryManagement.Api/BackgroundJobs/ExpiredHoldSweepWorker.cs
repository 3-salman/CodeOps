using LibraryManagement.Application.Common.Options;
using LibraryManagement.Application.Features.Reservations.Interfaces;
using Microsoft.Extensions.Options;

namespace LibraryManagement.Api.BackgroundJobs;

/// <summary>
/// Periodically transitions expired Pending / ReadyForPickup reservations to Expired and releases held copies.
/// </summary>
public sealed class ExpiredHoldSweepWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly LibraryPolicyOptions _options;
    private readonly ILogger<ExpiredHoldSweepWorker> _logger;

    public ExpiredHoldSweepWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<LibraryPolicyOptions> options,
        ILogger<ExpiredHoldSweepWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.EnableAutoExpiryWorker)
        {
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.HoldSweepIntervalMinutes));
        using var timer = new PeriodicTimer(interval);

        while (!stoppingToken.IsCancellationRequested &&
               await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();
                var result = await reservationService.ExpireStaleHoldsAsync(cancellationToken: stoppingToken);
                if (result.IsSuccess && result.Value.ExpiredCount > 0)
                {
                    _logger.LogInformation(
                        "Expired {ExpiredCount} stale reservations and released {ReleasedCopiesCount} copies.",
                        result.Value.ExpiredCount,
                        result.Value.ReleasedCopiesCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while expiring stale library reservations.");
            }
        }
    }
}
