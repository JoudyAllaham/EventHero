using System.Net.Http.Headers;
using EventHero.Application.Ai;
using EventHero.Application.Assignments;
using EventHero.Application.Events;
using EventHero.Application.Incidents;
using EventHero.Application.LostChildren;
using EventHero.Domain.Enums;
using EventHero.Web.Models;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Day 16: the field team's phone screen. Big, simple buttons for people on the move.
[Authorize(Roles = "FieldTeam")]
public class TeamController : AppController
{
    public TeamController(ApiClient api) : base(api) { }

    public async Task<IActionResult> Index()
    {
        var open = await Api.GetAsync<List<AssignmentDto>>("api/assignments/my");
        if (open.NeedsLogin) return await ReloginAsync();
        var all = await Api.GetAsync<List<AssignmentDto>>("api/assignments/my?includeFinished=true");

        // The AI's one-line summary for every open task (read in seconds while walking)
        var rows = await Task.WhenAll((open.Data ?? []).Select(async t =>
        {
            var s = await Api.PostAsync<SummaryDto>("api/ai/summarize", new SummarizeRequest { IncidentId = t.IncidentId });
            var u = await Api.GetAsync<List<ReportUpdateDto>>($"api/incidents/{t.IncidentId}/updates");
            return new TaskRow { Task = t, Summary = s.Data?.Summary, SummaryFromAi = s.Data?.FromAi == true, Updates = u.Data ?? [] };
        }));

        return View(new TeamTasksViewModel
        {
            Open = rows.OrderByDescending(r => r.Task.Priority).ThenBy(r => r.Task.AssignedAt).ToList(),
            Finished = (all.Data ?? []).Where(t => t.Status == AssignmentStatus.Resolved).Take(10).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Step(int id, AssignmentStatus status, string? note)
    {
        var r = await Api.PatchAsync<AssignmentDto>($"api/assignments/{id}/status",
            new UpdateAssignmentStatusRequest { Status = status, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim() });
        if (r.NeedsLogin) return await ReloginAsync();
        // Day 19: always say what happened AND what to do next
        var next = status switch
        {
            AssignmentStatus.Accepted => "Accepted. Next: go there and press \"On the way\".",
            AssignmentStatus.OnTheWay => "On the way. The visitor can see it. Next: press \"Arrived\" when you get there.",
            AssignmentStatus.Arrived => "Arrived. Next: fix it, add the \"after\" photo, then press \"Resolved\".",
            AssignmentStatus.Resolved => "Task resolved. Good job! You are free again.",
            _ => $"Status: {Html(status)}."
        };
        Flash(r.Ok ? next : r.Error ?? "That did not work.", r.Ok);
        return RedirectToAction(nameof(Index), null, $"task-{id}");
    }

    // Day 19: the group sent to CHECK answers: real or fake
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Check(int id, bool real, string? note)
    {
        var r = await Api.PostAsync<AssignmentDto>($"api/assignments/{id}/check",
            new CheckAnswerRequest { IsReal = real, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim() });
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok
            ? (real ? "Thanks! You confirmed it is real. The control room now sends the right team. You are free again."
                    : "Done. It is closed as a false report and the sender's account is blocked. You are free again.")
            : r.Error ?? "That did not work.", r.Ok);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Photo(int assignmentId, int incidentId, IFormFile? photo)
    {
        if (photo is not { Length: > 0 }) { Flash("Choose a photo first.", false); return RedirectToAction(nameof(Index)); }

        var r = await Api.PostFormAsync<IncidentImageDto>($"api/incidents/{incidentId}/images", () =>
        {
            var form = new MultipartFormDataContent();
            var content = new StreamContent(photo.OpenReadStream());
            content.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrEmpty(photo.ContentType) ? "application/octet-stream" : photo.ContentType);
            form.Add(content, "file", photo.FileName);
            return form;
        });
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? "Photo added. The visitor can see it." : r.Error ?? "The photo was not added.", r.Ok);
        return RedirectToAction(nameof(Index), null, $"task-{assignmentId}");
    }

    // Every team sees the missing children of their event (with the photo)
    public async Task<IActionResult> LostChildren()
    {
        var events = await Api.GetAsync<List<EventDto>>("api/events");
        if (events.NeedsLogin) return await ReloginAsync();

        var lists = await Task.WhenAll((events.Data ?? []).Where(e => e.IsActive).Select(e =>
            Api.GetAsync<List<LostChildDto>>($"api/lost-children?eventId={e.EventId}")));
        // Only the events this member works at answer OK (the API checks it)
        var children = lists.Where(l => l.Ok).SelectMany(l => l.Data ?? []).OrderByDescending(c => c.CreatedAt).ToList();
        return View(children);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Found(int id)
    {
        var r = await Api.PatchAsync<LostChildDto>($"api/lost-children/{id}/found", null);
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? $"{r.Data?.ChildName} found. Everyone was told." : r.Error ?? "That did not work.", r.Ok);
        return RedirectToAction(nameof(LostChildren));
    }

    private static string Html(AssignmentStatus s) => s == AssignmentStatus.OnTheWay ? "On the way" : s.ToString();
}
