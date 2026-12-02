using EventHero.Application.Ai;
using EventHero.Application.Notifications;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// AI help for the control room (Google Gemini)
[Route("api/ai")]
[Authorize]
public class AiController : ApiControllerBase
{
    private readonly IAiAnalysisService _ai;
    private readonly IDuplicateService _duplicates;
    private readonly INotificationService _notify;

    public AiController(IAiAnalysisService ai, IDuplicateService duplicates, INotificationService notify)
    {
        _ai = ai;
        _duplicates = duplicates;
        _notify = notify;
    }

    /// <summary>Day 14: possible duplicates of a report (same category, last 30 minutes, within 100 m, similar text checked by the AI).</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpGet("duplicates/{reportId:int}")]
    public async Task<IActionResult> Duplicates(int reportId) =>
        FromResult(await _duplicates.FindAsync(CurrentCaller, reportId));

    /// <summary>Day 14: the Admin decides this report is the same as another one. It is closed and linked to the main report.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("duplicates/{reportId:int}/merge")]
    public async Task<IActionResult> Merge(int reportId, MergeDuplicateRequest request)
    {
        var result = await _duplicates.MergeAsync(CurrentCaller, reportId, request.IntoIncidentId!.Value);
        if (result.Succeeded) await _notify.ReportMergedAsync(reportId); // the visitor is told why
        return FromResult(result);
    }

    /// <summary>Ask the AI which category fits a report. The answer is checked and saved.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("classify")]
    public async Task<IActionResult> Classify(ClassifyRequest request) =>
        FromResult(await _ai.ClassifyAsync(CurrentCaller, request.IncidentId!.Value));

    /// <summary>Ask the AI how urgent a report is: Low / Medium / High / Critical, with a reason and a confidence score.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("prioritize")]
    public async Task<IActionResult> Prioritize(PrioritizeRequest request) =>
        FromResult(await _ai.PrioritizeAsync(CurrentCaller, request.IncidentId!.Value));

    /// <summary>One short line about the report. If the AI is down: the first 100 characters + "AI unavailable".</summary>
    [Authorize(Roles = Roles.AnyAdmin + "," + Roles.FieldTeam)]
    [HttpPost("summarize")]
    public async Task<IActionResult> Summarize(SummarizeRequest request) =>
        FromResult(await _ai.SummarizeAsync(CurrentCaller, request.IncidentId!.Value));

    /// <summary>All AI results of one report, newest first.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpGet("analyses")]
    public async Task<IActionResult> GetForIncident([FromQuery] int incidentId) =>
        FromResult(await _ai.GetForIncidentAsync(CurrentCaller, incidentId));

    /// <summary>Accept the AI suggestion (the report changes) or ignore it. For a priority, the Admin can send their own "priority" instead.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("analyses/{id:int}/decision")]
    public async Task<IActionResult> Decide(int id, AiDecisionRequest request) =>
        FromResult(await _ai.DecideAsync(CurrentCaller, id, request.Accept!.Value, request.Priority));
}
