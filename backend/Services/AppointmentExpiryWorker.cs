using MassageProject.Api.Settings;
using Microsoft.Extensions.Options;

namespace MassageProject.Api.Services;

public sealed class AppointmentExpiryWorker(
    AppointmentExpiryProcessor processor,
    IOptions<AppointmentExpirySettings> options,
    ILogger<AppointmentExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // On .NET 8, do not hold up application startup with the first database call.
        await Task.Yield();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.IntervalSeconds));
        try
        {
            do
            {
                try
                {
                    var completed = await processor.ProcessAsync(stoppingToken);
                    if (completed > 0)
                    {
                        logger.LogInformation("Appointment expiry completed: {ExpiredCount} releases", completed);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Appointment expiry failed; unfinished releases will retry next cycle");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
    }
}
