using System.Net;
using EventHero.Application.Analytics;
using EventHero.Application.Events;
using EventHero.Web.Models;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Day 17: charts for the organizers, and the CSV / PDF downloads
[Authorize(Roles = "Admin,SuperAdmin")]
public class AnalyticsController : AppController
{
    public AnalyticsController(ApiClient api) : base(api) { }

    public async Task<IActionResult> Index(int? eventId)
    {
        var events = await Api.GetAsync<List<EventDto>>("api/events?includeInactive=true");
        if (events.NeedsLogin) return await ReloginAsync();

        var result = await Api.GetAsync<AnalyticsDto>("api/reports/analytics" + Query(eventId));
        if (result.NeedsLogin) return await ReloginAsync();
        if (result.Status == HttpStatusCode.Forbidden) return NotAllowed(result.Error);

        var mine = (events.Data ?? []).Where(e => User.IsInRole("SuperAdmin") || e.AdminUserId == CurrentUserId).ToList();

        // Day 19: visitor satisfaction: the stars of the chosen event (or of all my events)
        var reviews = new List<EventHero.Application.Reviews.EventReviewsDto>();
        foreach (var e in mine.Where(e => eventId == null || e.EventId == eventId))
        {
            var r = await Api.GetAsync<EventHero.Application.Reviews.EventReviewsDto>($"api/events/{e.EventId}/reviews");
            if (r.Ok && r.Data!.Count > 0) reviews.Add(r.Data);
        }

        return View(new AnalyticsViewModel
        {
            EventId = eventId,
            Events = mine,
            Data = result.Data,
            Error = result.Error,
            Reviews = reviews
        });
    }

    public async Task<IActionResult> Export(int? eventId, string format = "csv")
    {
        format = format == "pdf" ? "pdf" : "csv";
        var response = await Api.GetRawAsync($"api/reports/export{Query(eventId)}{(eventId == null ? "?" : "&")}format={format}");
        if (response.IsSuccessStatusCode)
        {
            HttpContext.Response.RegisterForDispose(response);
            var header = response.Content.Headers.ContentDisposition;
            var name = (header?.FileNameStar ?? header?.FileName)?.Trim('"') ?? "eventhero-reports." + format;
            return File(await response.Content.ReadAsStreamAsync(), response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream", name);
        }

        var status = response.StatusCode;
        response.Dispose();
        if (status == HttpStatusCode.Unauthorized) return await ReloginAsync();
        if (status == HttpStatusCode.Forbidden) return NotAllowed(null);
        Flash("The file could not be made. Please try again.", false);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    private static string Query(int? eventId) => eventId == null ? "" : "?eventId=" + eventId;
}
