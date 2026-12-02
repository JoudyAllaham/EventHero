using EventHero.Application.Weather;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EventHero.Infrastructure.Weather;

// A BackgroundService runs by itself while the API is on, with no request from anyone.
// Every 30 minutes it checks the weather of every running event.
public class WeatherBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<WeatherBackgroundService> _logger;
    private readonly TimeSpan _every;

    public WeatherBackgroundService(IServiceScopeFactory scopes, IConfiguration config, ILogger<WeatherBackgroundService> logger)
    {
        _scopes = scopes;
        _logger = logger;
        _every = TimeSpan.FromMinutes(Math.Max(1, config.GetValue("Weather:CheckEveryMinutes", 30)));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait a little after start, so the API is ready first
        try { await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); } catch (TaskCanceledException) { return; }

        using var timer = new PeriodicTimer(_every);
        do
        {
            try
            {
                // A new scope each time: the DbContext must not live forever
                using var scope = _scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IWeatherService>().CheckAllRunningEventsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Never stop the loop because of one bad check
                _logger.LogWarning(ex, "Weather check failed");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }
}
