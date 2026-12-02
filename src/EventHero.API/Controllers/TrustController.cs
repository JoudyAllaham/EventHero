using EventHero.Application.Trust;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Day 19: how much the Admin can trust a report, with the reasons
[Route("api/incidents/{id:int}/trust")]
[Authorize(Roles = Roles.AnyAdmin)]
public class TrustController : ApiControllerBase
{
    private readonly ITrustService _trust;

    public TrustController(ITrustService trust) => _trust = trust;

    /// <summary>Admin: the trust score (0-100), the level (High / Medium / Low / Fake) and the signs behind it.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(int id) => FromResult(await _trust.GetAsync(CurrentCaller, id));
}
