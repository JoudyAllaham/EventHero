using System.Globalization;
using System.Net.Http.Headers;
using EventHero.Application.Assignments;
using EventHero.Application.Categories;
using EventHero.Application.Events;
using EventHero.Application.Incidents;
using EventHero.Application.LostChildren;
using EventHero.Application.Notifications;
using EventHero.Domain.Constants;
using EventHero.Web.Models;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Day 15: the visitor's pages (mostly used on a phone)
[Authorize(Roles = "Visitor")]
public class VisitorController : AppController
{
    public VisitorController(ApiClient api) : base(api) { }

    // ---------- My reports ----------

    public async Task<IActionResult> Index()
    {
        var reports = await Api.GetAsync<List<IncidentDto>>("api/incidents/my-reports");
        if (reports.NeedsLogin) return await ReloginAsync();
        var notes = await Api.GetAsync<List<NotificationDto>>("api/notifications");

        if (!reports.Ok) Flash(reports.Error ?? "Your reports could not be loaded.", false);
        return View(new VisitorHomeViewModel
        {
            Reports = reports.Data ?? [],
            Notifications = (notes.Data ?? []).Take(5).ToList()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var report = await Api.GetAsync<IncidentDto>($"api/incidents/{id}");
        if (report.NeedsLogin) return await ReloginAsync();
        if (report.Status == System.Net.HttpStatusCode.Forbidden) return NotAllowed(report.Error);
        if (!report.Ok) { Flash(report.Error ?? "Report not found.", false); return RedirectToAction(nameof(Index)); }

        var updates = await Api.GetAsync<List<ReportUpdateDto>>($"api/incidents/{id}/updates");
        var photos = await Api.GetAsync<List<IncidentImageDto>>($"api/incidents/{id}/images");
        var review = await Api.GetAsync<EventHero.Application.Reviews.ReviewDto>($"api/incidents/{id}/review");

        return View(new ReportDetailsViewModel
        {
            Report = report.Data!,
            Updates = updates.Data ?? [],
            Photos = photos.Data ?? [],
            Review = review.Data
        });
    }

    // Day 19: rate the team (1-5 stars + a short review), once the report is resolved
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rate(int id, int? stars, string? comment)
    {
        if (stars is not (>= 1 and <= 5))
        {
            Flash("Tap 1 to 5 stars first.", false);
            return RedirectToAction(nameof(Details), null, new { id }, "rate");
        }
        var r = await Api.PostAsync<EventHero.Application.Reviews.ReviewDto>($"api/incidents/{id}/review",
            new EventHero.Application.Reviews.CreateReviewRequest { Stars = stars, Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim() });
        if (r.NeedsLogin) return await ReloginAsync();
        Flash(r.Ok ? $"Thank you! Your {stars}-star review was sent to {r.Data!.TeamName}." : r.Error ?? "Your review was not sent.", r.Ok);
        return RedirectToAction(nameof(Details), null, new { id }, "rate");
    }

    // Day 19: what visitors said about an event's teams
    public async Task<IActionResult> Reviews(int eventId)
    {
        var r = await Api.GetAsync<EventHero.Application.Reviews.EventReviewsDto>($"api/events/{eventId}/reviews");
        if (r.NeedsLogin) return await ReloginAsync();
        if (!r.Ok) { Flash(r.Error ?? "Event not found.", false); return RedirectToAction(nameof(Index)); }
        return View(new EventReviewsViewModel { Reviews = r.Data! });
    }

    // ---------- New report ----------

    [HttpGet]
    public async Task<IActionResult> Report()
    {
        var model = new ReportFormViewModel();
        if (!await FillListsAsync(model)) return await ReloginAsync();
        model.EventId = model.Events.FirstOrDefault()?.EventId;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Report(ReportFormViewModel model)
    {
        // Day 19: some types need a photo (fire, damage, cleaning). Fights and medical cases never do.
        if (model.Photo is not { Length: > 0 } && model.CategoryId is > 0)
        {
            var cats = await Api.GetAsync<List<CategoryDto>>("api/categories");
            var name = cats.Data?.FirstOrDefault(c => c.CategoryId == model.CategoryId)?.CategoryName;
            if (name != null && PhotoRules.For(name) == PhotoRule.Required)
                ModelState.AddModelError(nameof(model.Photo), $"A {name} report needs a photo. Tap \"Take a live photo\".");
        }

        if (!ModelState.IsValid)
        {
            await FillListsAsync(model);
            return View(model);
        }

        // "Not sure" -> "Other"; the AI reads the report right after it is sent and suggests the right type to the Admin
        var categoryId = model.CategoryId!.Value;
        if (categoryId == 0)
        {
            var cats = await Api.GetAsync<List<CategoryDto>>("api/categories");
            categoryId = cats.Data?.FirstOrDefault(c => c.CategoryName == "Other")?.CategoryId ?? 0;
        }

        var created = await Api.PostAsync<IncidentDto>("api/incidents", new CreateIncidentRequest
        {
            EventId = model.EventId!.Value,
            CategoryId = categoryId,
            ZoneId = model.ZoneId,
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            LocationDetails = string.IsNullOrWhiteSpace(model.LocationDetails) ? null : model.LocationDetails.Trim()
        });
        if (created.NeedsLogin) return await ReloginAsync();
        if (!created.Ok)
        {
            ModelState.AddModelError("", created.Error ?? "The report could not be sent.");
            await FillListsAsync(model);
            return View(model);
        }

        var report = created.Data!;
        // The photo goes second: if it fails, the report is still sent
        if (model.Photo is { Length: > 0 })
        {
            var photo = await Api.PostFormAsync<IncidentImageDto>($"api/incidents/{report.IncidentId}/images", () =>
            {
                var form = FileForm("file", model.Photo);
                form.Add(new StringContent(model.PhotoIsLive ? "true" : "false"), "isLive");
                return form;
            });
            if (!photo.Ok) Flash("Your report was sent, but the photo was not added: " + photo.Error, false);
        }

        // The next page opens with the full-screen "Report sent" screen
        TempData["JustSent"] = "report";
        return RedirectToAction(nameof(Details), new { id = report.IncidentId });
    }

    // ---------- SOS: hold the button 3 seconds, no typing ----------
    // A Critical Security report at the visitor's spot (or the event's center when the spot is unknown).
    // It reaches the control room like any report, with a pop-up, and then the team.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sos(int eventId, double latitude, double longitude, bool exactSpot)
    {
        var cats = await Api.GetAsync<List<CategoryDto>>("api/categories");
        if (cats.NeedsLogin) return await ReloginAsync();
        var security = cats.Data?.FirstOrDefault(c => c.CategoryName == "Security")
                    ?? cats.Data?.FirstOrDefault(c => c.CategoryName == "Other");
        if (security == null) { Flash("SOS could not be sent. Please use the report form.", false); return RedirectToAction(nameof(Report)); }

        var created = await Api.PostAsync<IncidentDto>("api/incidents", new CreateIncidentRequest
        {
            EventId = eventId,
            CategoryId = security.CategoryId,
            Title = "SOS: urgent help needed",
            Description = "Sent with the SOS button. The visitor needs help now and could not type. Go to the spot and use the chat.",
            Latitude = latitude,
            Longitude = longitude,
            LocationDetails = exactSpot ? "Visitor's exact spot (SOS)" : "Exact spot unknown: shown at the event's center (SOS)",
            IsSos = true
        });
        if (created.NeedsLogin) return await ReloginAsync();
        if (!created.Ok) { Flash("SOS not sent: " + (created.Error ?? "try again."), false); return RedirectToAction(nameof(Report), new { }); }

        TempData["JustSent"] = "sos";
        return RedirectToAction(nameof(Details), new { id = created.Data!.IncidentId });
    }

    // ---------- Lost child ----------

    [HttpGet]
    public async Task<IActionResult> LostChild(int? eventId)
    {
        var model = new LostChildFormViewModel();
        var events = await LoadEventsAsync();
        if (events == null) return await ReloginAsync();
        model.Events = events;
        // Opened from the report form: keep the event the visitor already chose
        model.EventId = events.FirstOrDefault(e => e.EventId == eventId)?.EventId ?? events.FirstOrDefault()?.EventId;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> LostChild(LostChildFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Events = await LoadEventsAsync() ?? [];
            return View(model);
        }

        var result = await Api.PostFormAsync<LostChildDto>("api/lost-children", () =>
        {
            var form = new MultipartFormDataContent();
            void Add(string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) form.Add(new StringContent(value), name); }
            Add("EventId", model.EventId!.Value.ToString(CultureInfo.InvariantCulture));
            Add("ChildName", model.ChildName.Trim());
            Add("Age", model.Age!.Value.ToString(CultureInfo.InvariantCulture));
            Add("Clothes", model.Clothes.Trim());
            Add("LastSeenZoneId", model.LastSeenZoneId?.ToString(CultureInfo.InvariantCulture));
            Add("Latitude", model.Latitude!.Value.ToString(CultureInfo.InvariantCulture));
            Add("Longitude", model.Longitude!.Value.ToString(CultureInfo.InvariantCulture));
            Add("MoreDetails", model.MoreDetails);
            Add("ContactPhone", model.ContactPhone);
            if (model.Photo is { Length: > 0 }) AddFile(form, "photo", model.Photo);
            return form;
        });
        if (result.NeedsLogin) return await ReloginAsync();
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Error ?? "The alert could not be sent.");
            model.Events = await LoadEventsAsync() ?? [];
            return View(model);
        }

        var child = result.Data!;
        if (child.PhotoWarning != null) Flash("The alert was sent, but: " + child.PhotoWarning, false);
        // Day 19: the same full-screen "sent" screen, with the lost-child words
        TempData["JustSent"] = "child";
        return RedirectToAction(nameof(Details), new { id = child.IncidentId });
    }

    // ---------- helpers ----------

    private async Task<bool> FillListsAsync(ReportFormViewModel model)
    {
        var events = await LoadEventsAsync();
        if (events == null) return false;
        model.Events = events;
        model.Categories = (await Api.GetAsync<List<CategoryDto>>("api/categories")).Data?.Where(c => c.IsActive).ToList() ?? [];
        return true;
    }

    // Events happening now first (a visitor reports during the event). null = must log in again.
    private async Task<List<EventDto>?> LoadEventsAsync()
    {
        var events = await Api.GetAsync<List<EventDto>>("api/events");
        if (events.NeedsLogin) return null;
        var list = (events.Data ?? []).Where(e => e.IsActive).ToList();
        var running = list.Where(e => e.IsRunningNow).ToList();
        return running.Count > 0 ? running : list;
    }

    private static MultipartFormDataContent FileForm(string name, IFormFile file)
    {
        var form = new MultipartFormDataContent();
        AddFile(form, name, file);
        return form;
    }

    private static void AddFile(MultipartFormDataContent form, string name, IFormFile file)
    {
        var content = new StreamContent(file.OpenReadStream());
        content.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType);
        form.Add(content, name, file.FileName);
    }
}
