using EventHero.Application.Common;

namespace EventHero.Application.Weather;

// The weather right now, as Open-Meteo gives it
public record WeatherNow(double TemperatureC, double FeelsLikeC, int HumidityPercent);

// Talks to the Open-Meteo API (free, no key). Returns null if it is down.
public interface IWeatherClient
{
    Task<WeatherNow?> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default);
}

public class WeatherDto
{
    public int EventId { get; set; }
    public double TemperatureC { get; set; }
    public double FeelsLikeC { get; set; }
    public int HumidityPercent { get; set; }
    public double HeatLimitC { get; set; }   // above this = heat alert (40°C)
    public bool IsHeatAlert { get; set; }
    public DateTime CheckedAt { get; set; }
}

public interface IWeatherService
{
    // Check one event now: ask Open-Meteo, save the reading, and send a heat alert if needed
    Task<ServiceResult<WeatherDto>> CheckEventAsync(int eventId);

    // The background service calls this every 30 minutes for every event that is running now
    Task CheckAllRunningEventsAsync(CancellationToken ct);

    // The last saved reading (for the dashboard)
    Task<WeatherDto?> GetLatestAsync(int eventId);
}
