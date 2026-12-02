using EventHero.Application.Events;
using EventHero.Application.Users;
using EventHero.Web.Models;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// The Super Admin adds a new event from the website (a match, a concert, an expo...),
// draws its area and zones on the map, and chooses its Admin.
[Authorize(Roles = "SuperAdmin")]
public class EventsController : AppController
{
    public EventsController(ApiClient api) : base(api) { }

    public async Task<IActionResult> Index()
    {
        var events = await Api.GetAsync<List<EventDto>>("api/events?includeInactive=true");
        if (events.NeedsLogin) return await ReloginAsync();
        if (!events.Ok) Flash(events.Error ?? "The events could not be loaded.", false);
        return View((events.Data ?? []).OrderByDescending(e => e.IsRunningNow).ThenByDescending(e => e.StartsAt).ToList());
    }

    [HttpGet]
    public IActionResult Create()
    {
        // A sensible start: tomorrow evening, for 4 hours
        var start = DateTime.Today.AddDays(1).AddHours(18);
        return View("Edit", new EventFormViewModel { StartsAt = start, EndsAt = start.AddHours(4) });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ev = await Api.GetAsync<EventDto>($"api/events/{id}");
        if (ev.NeedsLogin) return await ReloginAsync();
        if (!ev.Ok) { Flash(ev.Error ?? "Event not found.", false); return RedirectToAction(nameof(Index)); }

        var e = ev.Data!;
        var model = new EventFormViewModel
        {
            EventId = e.EventId, EventName = e.EventName, Type = e.Type, Venue = e.Venue, Description = e.Description,
            StartsAt = Local(e.StartsAt), EndsAt = Local(e.EndsAt),
            CenterLatitude = e.CenterLatitude, CenterLongitude = e.CenterLongitude, RadiusMeters = e.RadiusMeters,
            IsActive = e.IsActive, AdminUserId = e.AdminUserId, AdminName = e.AdminName
        };
        await FillAsync(model);
        return View(model);
    }

    // One action for "create" and "save changes"
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(EventFormViewModel model)
    {
        if (model.StartsAt != null && model.EndsAt != null && model.EndsAt <= model.StartsAt)
            ModelState.AddModelError(nameof(model.EndsAt), "The event must end after it starts.");
        if (!ModelState.IsValid) return await ShowAgainAsync(model);

        var body = new SaveEventRequest
        {
            EventName = model.EventName.Trim(), Type = model.Type, Venue = model.Venue.Trim(), Description = model.Description?.Trim(),
            StartsAt = Utc(model.StartsAt!.Value), EndsAt = Utc(model.EndsAt!.Value),
            CenterLatitude = model.CenterLatitude, CenterLongitude = model.CenterLongitude, RadiusMeters = model.RadiusMeters,
            IsActive = model.IsActive
        };
        var r = model.EventId == null
            ? await Api.PostAsync<EventDto>("api/events", body)
            : await Api.PutAsync<EventDto>($"api/events/{model.EventId}", body);
        if (r.NeedsLogin) return await ReloginAsync();
        if (!r.Ok)
        {
            ModelState.AddModelError("", r.Error ?? "The event could not be saved.");
            return await ShowAgainAsync(model);
        }

        Flash(model.EventId == null
            ? $"{r.Data!.EventName} was added. Now add its zones and choose its Admin."
            : "Changes saved. Visitors see them right away.");
        return RedirectToAction(nameof(Edit), new { id = r.Data!.EventId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddZone(int id, ZoneFormModel zone)
    {
        if (!ModelState.IsValid)
        {
            Flash(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct()), false);
            return RedirectToAction(nameof(Edit), null, new { id }, "zones");
        }
        var r = await Api.PostAsync<ZoneDto>($"api/events/{id}/zones", new SaveZoneRequest
        {
            ZoneName = zone.ZoneName.Trim(), Description = zone.Description?.Trim(), Latitude = zone.Latitude, Longitude = zone.Longitude
        });
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? $"Zone {r.Data!.ZoneName} added. Next: add more places, or choose the Admin below." : r.Error ?? "The zone could not be added.", r.Ok);
        return RedirectToAction(nameof(Edit), null, new { id }, "zones");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteZone(int id, int zoneId)
    {
        var r = await Api.DeleteAsync<object>($"api/zones/{zoneId}");
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? "Zone removed." : r.Error ?? "The zone could not be removed.", r.Ok);
        return RedirectToAction(nameof(Edit), null, new { id }, "zones");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignAdmin(int id, int adminUserId)
    {
        var r = await Api.PatchAsync<EventDto>($"api/events/{id}/admin", new AssignEventAdminRequest { AdminUserId = adminUserId });
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? $"{r.Data!.AdminName} now runs this event. Next: check the teams." : r.Error ?? "The Admin could not be set.", r.Ok);
        return RedirectToAction(nameof(Edit), null, new { id }, "admin");
    }

    // ---------- helpers ----------

    private async Task<IActionResult> ShowAgainAsync(EventFormViewModel model)
    {
        if (model.EventId != null) await FillAsync(model);
        return View("Edit", model);
    }

    private async Task FillAsync(EventFormViewModel model)
    {
        model.Zones = (await Api.GetAsync<List<ZoneDto>>($"api/events/{model.EventId}/zones")).Data ?? [];
        model.Admins = ((await Api.GetAsync<List<UserDto>>("api/users?role=Admin")).Data ?? []).Where(u => u.IsActive).ToList();
    }

    // The API keeps UTC; the form shows the local time
    private static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
    private static DateTime Utc(DateTime local) => DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime();
}
