using EventHero.Application.Analytics;
using EventHero.Application.Dashboard;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Numbers and statistics for the control room ("/api/reports" in the project brief)
[Route("api/reports")]
[Authorize(Roles = Roles.AnyAdmin)]
public class ReportsController : ApiControllerBase
{
    private readonly IDashboardService _dashboard;
    private readonly IMapService _map;
    private readonly IAnalyticsService _analytics;

    public ReportsController(IDashboardService dashboard, IMapService map, IAnalyticsService analytics)
    {
        _dashboard = dashboard;
        _map = map;
        _analytics = analytics;
    }

    /// <summary>All numbers of the charts page (categories, priorities, zones, hours, months, teams).</summary>
    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics([FromQuery] int? eventId) =>
        FromResult(await _analytics.GetAsync(CurrentCaller, eventId));

    /// <summary>Reports per month, and how many were resolved.</summary>
    [HttpGet("monthly")]
    public async Task<IActionResult> Monthly([FromQuery] int? eventId) =>
        FromResult(await _analytics.GetAsync(CurrentCaller, eventId), a => Ok(a.Monthly));

    /// <summary>Reports per category.</summary>
    [HttpGet("categories")]
    public async Task<IActionResult> Categories([FromQuery] int? eventId) =>
        FromResult(await _analytics.GetAsync(CurrentCaller, eventId), a => Ok(a.ByCategory));

    /// <summary>Tasks and average times of every team.</summary>
    [HttpGet("teams")]
    public async Task<IActionResult> Teams([FromQuery] int? eventId) =>
        FromResult(await _analytics.GetAsync(CurrentCaller, eventId), a => Ok(a.Teams));

    /// <summary>Download a file: format=csv (every report) or format=pdf (the summary).</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] int? eventId, [FromQuery] string format = "csv") =>
        FromResult(await _analytics.ExportAsync(CurrentCaller, eventId, format), f => File(f.Content, f.ContentType, f.FileName));

    /// <summary>The control room screen: counters, teams, charts and the latest 10 reports.</summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] int? eventId) =>
        FromResult(await _dashboard.GetAsync(CurrentCaller, eventId));

    /// <summary>The event map: the event center, its zones, and one pin per report. Filter by priority and status.</summary>
    [HttpGet("map")]
    public async Task<IActionResult> Map([FromQuery] int eventId, [FromQuery] MapQuery query) =>
        FromResult(await _map.GetMapAsync(CurrentCaller, eventId, query));

    /// <summary>The crowd heatmap: the reports of the last X minutes (default 30) as hot points.</summary>
    [HttpGet("heatmap")]
    public async Task<IActionResult> Heatmap([FromQuery] int eventId, [FromQuery] int minutes = 30) =>
        FromResult(await _map.GetHeatmapAsync(CurrentCaller, eventId, minutes));
}
