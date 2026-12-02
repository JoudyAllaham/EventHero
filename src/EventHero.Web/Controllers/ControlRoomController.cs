using EventHero.Application.Ai;
using EventHero.Application.Assignments;
using EventHero.Application.Common;
using EventHero.Application.Dashboard;
using EventHero.Application.Events;
using EventHero.Application.Incidents;
using EventHero.Application.LostChildren;
using EventHero.Application.Reviews;
using EventHero.Application.Trust;
using EventHero.Domain.Enums;
using EventHero.Web.Models;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Day 16: the Admin runs the whole event from one screen
[Authorize(Roles = "Admin,SuperAdmin")]
public class ControlRoomController : AppController
{
    public ControlRoomController(ApiClient api) : base(api) { }

    public async Task<IActionResult> Index(int? eventId)
    {
        var events = await Api.GetAsync<List<EventDto>>("api/events");
        if (events.NeedsLogin) return await ReloginAsync();

        // An Admin sees only their own events; the Super Admin sees all
        var mine = (events.Data ?? [])
            .Where(e => e.IsActive && (User.IsInRole("SuperAdmin") || e.AdminUserId == CurrentUserId))
            .OrderByDescending(e => e.IsRunningNow).ToList();
        var model = new ControlRoomViewModel { Events = mine };
        model.Event = mine.FirstOrDefault(e => e.EventId == eventId) ?? mine.FirstOrDefault();
        if (model.Event == null) return View(model);
        var id = model.Event.EventId;

        // Run the calls at the same time (faster screen)
        var boardTask = Api.GetAsync<DashboardDto>($"api/reports/dashboard?eventId={id}");
        var reportsTask = Api.GetAsync<PagedResult<IncidentDto>>($"api/incidents?eventId={id}&pageSize=20");
        var childrenTask = Api.GetAsync<List<LostChildDto>>($"api/lost-children?eventId={id}");
        var reviewsTask = Api.GetAsync<EventReviewsDto>($"api/events/{id}/reviews");
        await Task.WhenAll(boardTask, reportsTask, childrenTask, reviewsTask);

        model.Board = boardTask.Result.Data;
        model.LostChildren = childrenTask.Result.Data ?? [];
        model.Reviews = reviewsTask.Result.Data;

        // Open reports first, the most urgent on top
        var reports = (reportsTask.Result.Data?.Items ?? [])
            .OrderBy(r => r.Status is IncidentStatus.Resolved or IncidentStatus.Closed or IncidentStatus.Rejected)
            .ThenByDescending(r => r.Priority)
            .ThenByDescending(r => r.CreatedAt)
            .ToList();

        model.Reports = await Task.WhenAll(reports.Select(BuildRowAsync));
        return View(model);
    }

    // Day 19: big-screen mode for a wall screen or the projector. The same data, big and simple, refreshes by itself.
    public async Task<IActionResult> Screen(int? eventId)
    {
        var result = await Index(eventId);
        if (result is not ViewResult { Model: ControlRoomViewModel model }) return result;
        if (model.Event != null)
            model.Teams = (await Api.GetAsync<List<EventHero.Application.Teams.TeamDto>>($"api/teams?eventId={model.Event.EventId}")).Data ?? [];
        ViewData["BigScreen"] = true;
        return View(model);
    }

    // For one report: the AI suggestions still waiting for a decision, and the closest free teams
    private async Task<ReportRow> BuildRowAsync(IncidentDto r)
    {
        var row = new ReportRow { Report = r };
        // The story is used by the small timeline on every card
        row.Updates = (await Api.GetAsync<List<ReportUpdateDto>>($"api/incidents/{r.IncidentId}/updates")).Data ?? [];
        if (!row.IsOpen) return row;

        // Day 19: how much to trust it, and the free groups that can go and check it
        var trustTask = Api.GetAsync<TrustDto>($"api/incidents/{r.IncidentId}/trust");
        var checkersTask = Api.GetAsync<List<TeamSuggestionDto>>($"api/assignments/check-suggestions?incidentId={r.IncidentId}");
        await Task.WhenAll(trustTask, checkersTask);
        row.Trust = trustTask.Result.Data;
        row.Checkers = checkersTask.Result.Data ?? [];

        var ai = await Api.GetAsync<List<AiAnalysisDto>>($"api/ai/analyses?incidentId={r.IncidentId}");
        var waiting = (ai.Data ?? []).Where(a => a.Accepted == null).ToList();
        row.CategoryTip = waiting.FirstOrDefault(a => a.Kind == "Classify" && !a.SameAsVisitor);
        row.PriorityTip = waiting.FirstOrDefault(a => a.Kind == "Priority" && a.SuggestedPriority != a.CurrentPriority);

        if (row.CanAssign)
            row.Teams = (await Api.GetAsync<List<TeamSuggestionDto>>($"api/assignments/suggestions?incidentId={r.IncidentId}")).Data ?? [];
        return row;
    }

    // ---------- buttons ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, IncidentStatus status, int eventId, bool fake = false)
    {
        var note = status == IncidentStatus.Rejected
            ? (fake ? "Checked: this report was not real." : "The control room decided no team is needed.")
            : status == IncidentStatus.Approved ? "Checked by the control room." : null;
        var r = await Api.PatchAsync<IncidentDto>($"api/incidents/{id}/status",
            new UpdateIncidentStatusRequest { Status = status, Note = note, IsFake = fake });
        var msg = status switch
        {
            IncidentStatus.Approved => $"Approved {r.Data?.ReferenceNumber}. Next: send a team.",
            IncidentStatus.Rejected when fake => $"Rejected {r.Data?.ReferenceNumber} as fake. The sender got a strike (3 = blocked).",
            IncidentStatus.Rejected => $"Rejected {r.Data?.ReferenceNumber}. The visitor was told why.",
            _ => $"Report {r.Data?.ReferenceNumber} is now {status}."
        };
        return await DoneAsync(r, msg, eventId);
    }

    // Day 19: one button does the whole step: send a group to check it, send the team to fix it, or both at once.
    // Sending a fix team also approves the report.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Dispatch(int id, int eventId, int? fixTeamId, int? checkTeamId)
    {
        var parts = new List<string>();
        if (fixTeamId is > 0)
        {
            var report = await Api.GetAsync<IncidentDto>($"api/incidents/{id}");
            if (report.NeedsLogin) return await ReloginAsync();
            if (report.Data?.Status == IncidentStatus.New)
                await Api.PatchAsync<IncidentDto>($"api/incidents/{id}/status",
                    new UpdateIncidentStatusRequest { Status = IncidentStatus.Approved, Note = "Checked by the control room." });

            var fix = await Api.PostAsync<AssignmentDto>("api/assignments", new CreateAssignmentRequest { IncidentId = id, TeamId = fixTeamId, Kind = AssignmentKind.Fix });
            if (!fix.Ok) return await DoneAsync(fix, "", eventId);
            parts.Add($"{fix.Data!.TeamName} is on the way to fix it");
        }
        if (checkTeamId is > 0)
        {
            var check = await Api.PostAsync<AssignmentDto>("api/assignments", new CreateAssignmentRequest { IncidentId = id, TeamId = checkTeamId, Kind = AssignmentKind.Check });
            if (!check.Ok) return await DoneAsync(check, "", eventId);
            parts.Add($"{check.Data!.TeamName} is going to check it");
        }
        if (parts.Count == 0) { Flash("Choose a group first.", false); return RedirectToAction(nameof(Index), new { eventId }); }

        var next = checkTeamId is > 0 ? " Next: wait for the answer (Real or Fake). You will get a pop-up." : " Next: follow the steps on the card.";
        Flash("Sent. " + string.Join(", and ", parts) + "." + next);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Priority(int id, IncidentPriority priority, int eventId)
    {
        var r = await Api.PatchAsync<IncidentDto>($"api/incidents/{id}/priority", new UpdateIncidentPriorityRequest { Priority = priority });
        return await DoneAsync(r, $"Priority set to {priority}.", eventId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AiDecision(int analysisId, bool accept, int eventId)
    {
        var r = await Api.PostAsync<AiAnalysisDto>($"api/ai/analyses/{analysisId}/decision", new AiDecisionRequest { Accept = accept });
        return await DoneAsync(r, accept ? "AI suggestion accepted." : "AI suggestion ignored.", eventId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, int teamId, int eventId)
    {
        var r = await Api.PostAsync<AssignmentDto>("api/assignments", new CreateAssignmentRequest { IncidentId = id, TeamId = teamId });
        return await DoneAsync(r, $"{r.Data?.TeamName} is on the way. Next: follow the steps on the card.", eventId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Found(int id, int eventId)
    {
        var r = await Api.PatchAsync<LostChildDto>($"api/lost-children/{id}/found", null);
        return await DoneAsync(r, $"{r.Data?.ChildName} found. The parent was told.", eventId);
    }

    private async Task<IActionResult> DoneAsync<T>(ApiResult<T> r, string okMessage, int eventId)
    {
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? okMessage : r.Error ?? "That did not work.", r.Ok);
        return RedirectToAction(nameof(Index), new { eventId });
    }
}
