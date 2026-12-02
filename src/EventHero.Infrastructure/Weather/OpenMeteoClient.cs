using System.Globalization;
using System.Text.Json;
using EventHero.Application.Weather;
using Microsoft.Extensions.Logging;

namespace EventHero.Infrastructure.Weather;

// Open-Meteo: a free weather API, no key needed (REST + JSON).
// GET forecast?latitude=..&longitude=..&current=temperature_2m,apparent_temperature,relative_humidity_2m
public class OpenMeteoClient : IWeatherClient
{
    private readonly HttpClient _http;
    private readonly ILogger<OpenMeteoClient> _logger;

    public OpenMeteoClient(HttpClient http, ILogger<OpenMeteoClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<WeatherNow?> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default)
    {
        var lat = latitude.ToString(CultureInfo.InvariantCulture);
        var lng = longitude.ToString(CultureInfo.InvariantCulture);
        try
        {
            using var response = await _http.GetAsync(
                $"forecast?latitude={lat}&longitude={lng}&current=temperature_2m,apparent_temperature,relative_humidity_2m", ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Open-Meteo answered {Status}", (int)response.StatusCode);
                return null;
            }

            // { "current": { "temperature_2m": 31.2, "apparent_temperature": 35.0, "relative_humidity_2m": 55 } }
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var current = doc.RootElement.GetProperty("current");
            return new WeatherNow(
                current.GetProperty("temperature_2m").GetDouble(),
                current.GetProperty("apparent_temperature").GetDouble(),
                (int)Math.Round(current.GetProperty("relative_humidity_2m").GetDouble()));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Weather down: no alert this time, the app keeps working
            _logger.LogWarning(ex, "Open-Meteo call failed");
            return null;
        }
    }
}
