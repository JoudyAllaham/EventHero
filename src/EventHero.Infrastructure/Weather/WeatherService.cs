using EventHero.Application.Common;
using EventHero.Application.Notifications;
using EventHero.Application.Weather;
using EventHero.Domain.Entities;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EventHero.Infrastructure.Weather;

public class WeatherService : IWeatherService
{
    private readonly EventHeroDbContext _db;
    private readonly IWeatherClient _weather;
    private readonly INotificationService _notify;
    private readonly ILogger<WeatherService> _logger;
    private readonly double _heatLimit;

    public WeatherService(EventHeroDbContext db, IWeatherClient weather, INotificationService notify,
                          IConfiguration config, ILogger<WeatherService> logger)
    {
        _db = db;
        _weather = weather;
        _notify = notify;
        _logger = logger;
        _heatLimit = config.GetValue("Weather:HeatLimitC", 40.0);
    }

    public async Task<ServiceResult<WeatherDto>> CheckEventAsync(int eventId)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return ServiceResult<WeatherDto>.NotFound("Event not found.");

        var now = await _weather.GetCurrentAsync(ev.CenterLatitude, ev.CenterLongitude);
        if (now == null) return ServiceResult<WeatherDto>.Fail("The weather service is not available now. Please try again later.");

        var hot = now.TemperatureC > _heatLimit;

        // Only one heat alert every 2 hours per event, so the teams are not flooded
        var alertedRecently = await _db.WeatherReadings.AnyAsync(w => w.EventId == eventId && w.IsHeatAlert
                                                                   && w.CheckedAt > DateTime.UtcNow.AddHours(-2));
        var sendAlert = hot && !alertedRecently;

        var reading = new WeatherReading
        {
            EventId = eventId,
            TemperatureC = now.TemperatureC,
            FeelsLikeC = now.FeelsLikeC,
            HumidityPercent = now.HumidityPercent,
            IsHeatAlert = sendAlert,
            CheckedAt = DateTime.UtcNow
        };
        _db.WeatherReadings.Add(reading);
        await _db.SaveChangesAsync();

        if (sendAlert) await _notify.HeatAlertAsync(eventId, now.TemperatureC, now.FeelsLikeC);

        return ServiceResult<WeatherDto>.Ok(ToDto(reading, hot));
    }

    public async Task CheckAllRunningEventsAsync(CancellationToken ct)
    {
        var nowUtc = DateTime.UtcNow;
        var running = await _db.Events.Where(e => e.IsActive && e.StartsAt <= nowUtc && e.EndsAt >= nowUtc)
                                      .Select(e => e.EventId).ToListAsync(ct);
        foreach (var id in running)
        {
            if (ct.IsCancellationRequested) return;
            var result = await CheckEventAsync(id);
            if (!result.Succeeded) _logger.LogWarning("Weather check for event {Id} failed: {Error}", id, result.Error);
        }
    }

    public async Task<WeatherDto?> GetLatestAsync(int eventId)
    {
        var last = await _db.WeatherReadings.Where(w => w.EventId == eventId)
                                            .OrderByDescending(w => w.CheckedAt).FirstOrDefaultAsync();
        return last == null ? null : ToDto(last, last.TemperatureC > _heatLimit);
    }

    private WeatherDto ToDto(WeatherReading w, bool hot) => new()
    {
        EventId = w.EventId,
        TemperatureC = w.TemperatureC,
        FeelsLikeC = w.FeelsLikeC,
        HumidityPercent = w.HumidityPercent,
        HeatLimitC = _heatLimit,
        IsHeatAlert = hot,
        CheckedAt = w.CheckedAt
    };
}
