using EventHero.Application.Events;
using EventHero.Application.Reviews;
using EventHero.Application.Teams;
using EventHero.Application.Users;
using EventHero.Domain.Enums;
using EventHero.Web.Models;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Day 19: the Admin sees every team of the event: its groups, where they stand, who is in them,
// who is free, and how visitors rated them. Members can be added or removed here.
[Authorize(Roles = "Admin,SuperAdmin")]
public class TeamsController : AppController
{
    public TeamsController(ApiClient api) : base(api) { }

    public async Task<IActionResult> Index(int? eventId)
    {
        var events = await Api.GetAsync<List<EventDto>>("api/events");
        if (events.NeedsLogin) return await ReloginAsync();
        var mine = (events.Data ?? [])
            .Where(e => e.IsActive && (User.IsInRole("SuperAdmin") || e.AdminUserId == CurrentUserId))
            .OrderByDescending(e => e.IsRunningNow).ToList();
        var model = new TeamsPageViewModel { Events = mine };
        model.Event = mine.FirstOrDefault(e => e.EventId == eventId) ?? mine.FirstOrDefault();
        if (model.Event == null) return View(model);
        var id = model.Event.EventId;

        var teamsTask = Api.GetAsync<List<TeamDto>>($"api/teams?eventId={id}");
        var usersTask = Api.GetAsync<List<UserDto>>("api/users?role=FieldTeam");
        var reviewsTask = Api.GetAsync<EventReviewsDto>($"api/events/{id}/reviews");
        await Task.WhenAll(teamsTask, usersTask, reviewsTask);
        model.FieldUsers = (usersTask.Result.Data ?? []).Where(u => u.IsActive).OrderBy(u => u.FullName).ToList();
        model.Reviews = reviewsTask.Result.Data;

        var groups = await Task.WhenAll((teamsTask.Result.Data ?? []).Select(async t => new GroupRow
        {
            Team = t,
            Members = (await Api.GetAsync<List<TeamMemberDto>>($"api/teams/{t.TeamId}/members")).Data ?? [],
            Rating = model.Reviews?.Teams.FirstOrDefault(r => r.TeamId == t.TeamId)
        }));
        model.Departments = groups
            .GroupBy(g => g.Team.CategoryName)
            .Select(d => new DepartmentRow { Name = d.Key, Groups = d.OrderBy(g => g.Team.TeamName).ToList() })
            .OrderBy(d => d.Name).ToList();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(int teamId, int userId, int eventId)
    {
        var r = await Api.PostAsync<List<TeamMemberDto>>($"api/teams/{teamId}/members", new AddTeamMemberRequest { UserId = userId });
        return await DoneAsync(r.NeedsLogin, r.Ok, r.Error, "Member added. They now get this group's tasks on their phone.", eventId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(int teamId, int userId, int eventId)
    {
        var r = await Api.DeleteAsync<object>($"api/teams/{teamId}/members/{userId}");
        return await DoneAsync(r.NeedsLogin, r.Ok, r.Error, "Member removed from the group.", eventId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int teamId, TeamStatus status, int eventId)
    {
        var r = await Api.PatchAsync<TeamDto>($"api/teams/{teamId}/status", new UpdateTeamStatusRequest { Status = status });
        var msg = status == TeamStatus.OffDuty ? "The group is off duty. It gets no new tasks." : "The group is available for new tasks.";
        return await DoneAsync(r.NeedsLogin, r.Ok, r.Error, msg, eventId);
    }

    private async Task<IActionResult> DoneAsync(bool needsLogin, bool ok, string? error, string okMessage, int eventId)
    {
        if (needsLogin) return await ReloginAsync();
        Flash(ok ? okMessage : error ?? "That did not work.", ok);
        return RedirectToAction(nameof(Index), new { eventId });
    }
}
