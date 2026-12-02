using EventHero.Application.Weather;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Day 14: the weather at the venue (Open-Meteo). It is also checked by itself every 30 minutes.
[Route("api/weather")]
[Authorize(Roles = Roles.AnyAdmin + "," + Roles.FieldTeam)]
public class WeatherController : ApiControllerBase
{
    private readonly IWeatherService _weather;

    public WeatherController(IWeatherService weather) => _weather = weather;

    /// <summary>The last weather check of an event (null if none yet).</summary>
    [HttpGet]
    public async Task<IActionResult> GetLatest([FromQuery] int eventId) =>
        Ok(await _weather.GetLatestAsync(eventId));

    /// <summary>Admin: check the weather now (without waiting 30 minutes). Sends a heat alert if it is above 40°C.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("check")]
    public async Task<IActionResult> CheckNow([FromQuery] int eventId) =>
        FromResult(await _weather.CheckEventAsync(eventId));
}
