using EventHero.Application.Integrations;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Day 14: test the outside services (Gemini, Brevo, Open-Meteo, OpenStreetMap, Nominatim)
[Route("api/system")]
[Authorize(Roles = Roles.AnyAdmin)]
public class SystemController : ApiControllerBase
{
    private readonly IIntegrationCheckService _checks;

    public SystemController(IIntegrationCheckService checks) => _checks = checks;

    /// <summary>One real request to every outside service: which ones work now, how fast, and the fallback if one is down.</summary>
    [HttpGet("integrations")]
    public async Task<IActionResult> Integrations() => Ok(await _checks.CheckAllAsync());
}
