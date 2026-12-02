using System.Diagnostics;
using EventHero.Application.Ai;
using EventHero.Application.Integrations;
using EventHero.Application.Notifications;
using EventHero.Application.Weather;

namespace EventHero.Infrastructure.Integrations;

// Day 14: "Test external API integrations".
// One real request to every outside service, and what the app does when each one is down.
public class IntegrationCheckService : IIntegrationCheckService
{
    private readonly IAiClient _ai;
    private readonly IEmailSender _email;
    private readonly IWeatherClient _weather;
    private readonly IHttpClientFactory _http;

    public IntegrationCheckService(IAiClient ai, IEmailSender email, IWeatherClient weather, IHttpClientFactory http)
    {
        _ai = ai;
        _email = email;
        _weather = weather;
        _http = http;
    }

    public async Task<IList<IntegrationStatusDto>> CheckAllAsync()
    {
        // Run all checks at the same time (faster)
        var checks = await Task.WhenAll(
            RunAsync("Gemini (AI)", _ai.IsConfigured,
                async () => await _ai.SummarizeAsync("Spilled drink", "Someone spilled a drink on the stairs near Gate 2.") != null,
                "If down: the report is still saved; summary uses the first 100 characters; duplicates use word matching."),
            RunAsync("Brevo (email)", _email.IsConfigured,
                () => _email.CheckAsync(),
                "If down: no email is sent; pop-ups and the report still work."),
            RunAsync("Open-Meteo (weather)", true,
                async () => await _weather.GetCurrentAsync(25.42, 51.49) != null,
                "If down: no heat alert this time; it tries again in 30 minutes."),
            RunAsync("OpenStreetMap (map tiles)", true,
                () => OkAsync("https://tile.openstreetmap.org/0/0/0.png"),
                "If down: the map is grey, but pins, lists and pop-ups still work."),
            RunAsync("Nominatim (addresses)", true,
                () => OkAsync("https://nominatim.openstreetmap.org/status?format=json"),
                "If down: the visitor types the place details by hand."));

        return checks;
    }

    private static async Task<IntegrationStatusDto> RunAsync(string name, bool configured, Func<Task<bool>> test, string fallback)
    {
        var dto = new IntegrationStatusDto { Name = name, Configured = configured };
        if (!configured)
        {
            dto.Message = "Not set up (no key). " + fallback;
            return dto;
        }

        var watch = Stopwatch.StartNew();
        try { dto.Working = await test(); }
        catch { dto.Working = false; } // a check must never crash the page
        dto.Milliseconds = watch.ElapsedMilliseconds;
        dto.Message = dto.Working ? "OK" : "Not answering. " + fallback;
        return dto;
    }

    private async Task<bool> OkAsync(string url)
    {
        using var response = await _http.CreateClient("outside").GetAsync(url);
        return response.IsSuccessStatusCode;
    }
}
