using EventHero.Application.Reviews;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Day 19: the visitor rates the team (1-5 stars + a short review) after the report is resolved
[Authorize]
public class ReviewsController : ApiControllerBase
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    /// <summary>Visitor: rate the team of my resolved report (one time).</summary>
    [Authorize(Roles = Roles.Visitor)]
    [HttpPost("api/incidents/{id:int}/review")]
    public async Task<IActionResult> Create(int id, CreateReviewRequest request) =>
        FromResult(await _reviews.CreateAsync(CurrentCaller, id, request));

    /// <summary>The review of one report (empty if there is none yet).</summary>
    [HttpGet("api/incidents/{id:int}/review")]
    public async Task<IActionResult> GetForIncident(int id) =>
        FromResult(await _reviews.GetForIncidentAsync(CurrentCaller, id));

    /// <summary>All the reviews of an event: the average, each team's average and the latest reviews.</summary>
    [HttpGet("api/events/{id:int}/reviews")]
    public async Task<IActionResult> GetForEvent(int id) =>
        FromResult(await _reviews.GetForEventAsync(id));
}
