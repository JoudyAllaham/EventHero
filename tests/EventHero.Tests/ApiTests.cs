using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using EventHero.Application.Auth;
using EventHero.Application.Assignments;
using EventHero.Domain.Entities;
using EventHero.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EventHero.Tests;

// Day 18, parts 1 and 2: real HTTP calls: the right status code, and who may do what
public class ApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static void Is(HttpStatusCode expected, HttpResponseMessage r) => Assert.Equal(expected, r.StatusCode);

    // ---------- status codes ----------

    [Theory]
    [InlineData("api/events")]
    [InlineData("api/categories")]
    [InlineData("api/events/1/zones")]
    [InlineData("api/incidents/my-reports")]
    [InlineData("api/notifications")]
    [InlineData("api/auth/profile")]
    public async Task Visitor_pages_answer_200(string url) => Is(HttpStatusCode.OK, await api.As("visitor").GetAsync(url));

    [Theory]
    [InlineData("api/incidents")]
    [InlineData("api/teams")]
    [InlineData("api/teams/1/members")]
    [InlineData("api/users")]
    [InlineData("api/reports/dashboard?eventId=1")]
    [InlineData("api/reports/map?eventId=1")]
    [InlineData("api/reports/heatmap?eventId=1")]
    [InlineData("api/reports/analytics?eventId=1")]
    [InlineData("api/reports/monthly")]
    [InlineData("api/reports/categories")]
    [InlineData("api/reports/teams")]
    [InlineData("api/reports/export?format=csv")]
    [InlineData("api/reports/export?format=pdf")]
    [InlineData("api/lost-children?eventId=1")]
    public async Task Admin_pages_answer_200(string url) => Is(HttpStatusCode.OK, await api.As("admin").GetAsync(url));

    [Theory]
    [InlineData("api/assignments/my")]
    [InlineData("api/lost-children?eventId=1")]
    public async Task Team_pages_answer_200(string url) => Is(HttpStatusCode.OK, await api.As("team").GetAsync(url));

    [Fact]
    public async Task New_report_answers_201() => Assert.StartsWith("EH-", (await api.SendReportAsync()).ReferenceNumber);

    [Fact]
    public async Task Wrong_data_answers_400()
    {
        Is(HttpStatusCode.BadRequest, await api.As("visitor").PostAsJsonAsync("api/incidents", new { eventId = 1, title = "x" }));
        Is(HttpStatusCode.BadRequest, await api.As("visitor").PostAsJsonAsync("api/incidents", ApiFixture.Report(lat: 10)));
        Is(HttpStatusCode.BadRequest, await api.As("admin").GetAsync("api/reports/export?format=exe"));
    }

    [Theory]
    [InlineData("admin", "api/incidents/99999")]
    [InlineData("admin", "api/incidents/99999/updates")]
    [InlineData("admin", "api/ai/duplicates/99999")]
    [InlineData("admin", "api/assignments/suggestions?incidentId=99999")]
    [InlineData("admin", "api/reports/analytics?eventId=99999")]
    [InlineData("admin", "api/teams/99999")]
    [InlineData("visitor", "api/no-such-page")]
    public async Task Missing_things_answer_404(string who, string url) => Is(HttpStatusCode.NotFound, await api.As(who).GetAsync(url));

    // ---------- who are you? (401) ----------

    [Fact]
    public async Task Wrong_password_is_rejected() =>
        Is(HttpStatusCode.Unauthorized, await api.Client().PostAsJsonAsync("api/auth/login", new { email = "admin@x.test", password = "wrong" }));

    [Fact]
    public async Task No_account_gives_the_same_answer_as_a_wrong_password()
    {
        async Task<string> Login(string email) =>
            await (await api.Client().PostAsJsonAsync("api/auth/login", new { email, password = "wrong" })).Content.ReadAsStringAsync();
        Assert.Equal(await Login("admin@x.test"), await Login("nobody@x.test"));
    }

    [Theory]
    [InlineData("api/incidents")]
    [InlineData("api/incidents/my-reports")]
    [InlineData("api/assignments/my")]
    [InlineData("api/reports/dashboard")]
    [InlineData("api/notifications")]
    [InlineData("api/users")]
    [InlineData("api/system/integrations")]
    public async Task No_token_answers_401(string url) => Is(HttpStatusCode.Unauthorized, await api.Client().GetAsync(url));

    private static string Token(DateTime expires, string key) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "1"), new(ClaimTypes.Role, "Admin")]),
        Issuer = ApiFixture.Issuer, Audience = ApiFixture.Audience,
        NotBefore = DateTime.UtcNow.AddHours(-2), IssuedAt = DateTime.UtcNow.AddHours(-2), Expires = expires,
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
    });

    [Fact]
    public async Task Expired_token_answers_401() =>
        Is(HttpStatusCode.Unauthorized, await api.Client(Token(DateTime.UtcNow.AddMinutes(-5), ApiFixture.JwtKey)).GetAsync("api/users"));

    [Fact]
    public async Task Fake_token_answers_401() =>
        Is(HttpStatusCode.Unauthorized, await api.Client(Token(DateTime.UtcNow.AddHours(1), new string('x', 40))).GetAsync("api/users"));

    [Fact]
    public async Task Refresh_token_works_only_once()
    {
        var email = Guid.NewGuid().ToString("N") + "@x.test";
        var reg = await api.Client().PostAsJsonAsync("api/auth/register",
            new { fullName = "New Visitor", email, phoneNumber = "+974" + Random.Shared.Next(10000000, 99999999), password = ApiFixture.Password });
        var auth = (await reg.Content.ReadFromJsonAsync<AuthResponse>(ApiFixture.Json))!;
        Assert.Equal(["Visitor"], auth.Roles); // a new account is always a visitor

        var body = new { refreshToken = auth.RefreshToken };
        Is(HttpStatusCode.OK, await api.Client().PostAsJsonAsync("api/auth/refresh-token", body));
        Is(HttpStatusCode.Unauthorized, await api.Client().PostAsJsonAsync("api/auth/refresh-token", body));
    }

    // ---------- you are not allowed (403) ----------

    [Theory]
    [InlineData("api/incidents")]
    [InlineData("api/teams")]
    [InlineData("api/users")]
    [InlineData("api/reports/dashboard")]
    [InlineData("api/reports/map?eventId=1")]
    [InlineData("api/reports/analytics")]
    [InlineData("api/reports/export?format=csv")]
    [InlineData("api/ai/analyses?incidentId=1")]
    [InlineData("api/ai/duplicates/1")]
    [InlineData("api/assignments/suggestions?incidentId=1")]
    [InlineData("api/assignments/my")]
    [InlineData("api/weather?eventId=1")]
    [InlineData("api/lost-children?eventId=1")]
    [InlineData("api/system/integrations")]
    public async Task Visitor_cant_open_staff_pages(string url) => Is(HttpStatusCode.Forbidden, await api.As("visitor").GetAsync(url));

    [Fact]
    public async Task Visitor_cant_use_admin_buttons()
    {
        var v = api.As("visitor");
        Is(HttpStatusCode.Forbidden, await v.PatchAsJsonAsync("api/incidents/1/status", new { status = "Approved" }));
        Is(HttpStatusCode.Forbidden, await v.PatchAsJsonAsync("api/incidents/1/priority", new { priority = "Low" }));
        Is(HttpStatusCode.Forbidden, await v.PostAsJsonAsync("api/assignments", new { incidentId = 1, teamId = 1 }));
        Is(HttpStatusCode.Forbidden, await v.PatchAsync("api/lost-children/1/found", null));
    }

    [Fact]
    public async Task Admin_cant_create_events() => Is(HttpStatusCode.Forbidden, await api.As("admin").PostAsJsonAsync("api/events", new { }));

    [Fact]
    public async Task Admin_cant_see_another_event()
    {
        var id = 0;
        await api.InDbAsync(async db =>
        {
            var ev = new Event { EventName = "Not yours", Venue = "X", StartsAt = DateTime.UtcNow, EndsAt = DateTime.UtcNow.AddDays(1), RadiusMeters = 100 };
            db.Events.Add(ev);
            await db.SaveChangesAsync();
            id = ev.EventId;
        });
        foreach (var page in new[] { "dashboard", "map", "heatmap", "analytics", "export" })
            Is(HttpStatusCode.Forbidden, await api.As("admin").GetAsync($"api/reports/{page}?eventId={id}"));
        Is(HttpStatusCode.OK, await api.As("super").GetAsync($"api/reports/analytics?eventId={id}"));
    }

    [Fact]
    public async Task Visitor_cant_open_another_visitors_report()
    {
        var report = await api.SendReportAsync();
        var reg = await api.Client().PostAsJsonAsync("api/auth/register", new
        {
            fullName = "Other Visitor", email = Guid.NewGuid().ToString("N") + "@x.test",
            phoneNumber = "+974" + Random.Shared.Next(10000000, 99999999), password = ApiFixture.Password
        });
        var other = api.Client((await reg.Content.ReadFromJsonAsync<AuthResponse>(ApiFixture.Json))!.AccessToken);

        Is(HttpStatusCode.Forbidden, await other.GetAsync($"api/incidents/{report.IncidentId}"));
        Is(HttpStatusCode.Forbidden, await other.GetAsync($"api/incidents/{report.IncidentId}/updates"));
        Is(HttpStatusCode.Forbidden, await other.GetAsync($"api/incidents/{report.IncidentId}/images"));
    }

    // Not only the code of one service: the whole door, with a real second team
    [Fact]
    public async Task Team_member_cant_open_another_teams_task()
    {
        var report = await api.SendReportAsync(category: 3);
        var taskId = 0;
        await api.InDbAsync(async db =>
        {
            var otherTeam = new FieldTeam { EventId = 1, TeamName = "Other cleaners " + Guid.NewGuid().ToString("N")[..6], CategoryId = 3 };
            db.FieldTeams.Add(otherTeam); // the demo member is NOT in this team
            await db.SaveChangesAsync();
            var task = new Assignment { IncidentId = report.IncidentId, TeamId = otherTeam.TeamId, AssignedById = api.Login("admin").UserId };
            db.Assignments.Add(task);
            await db.SaveChangesAsync();
            taskId = task.AssignmentId;
        });
        var team = api.As("team");

        Is(HttpStatusCode.Forbidden, await team.PatchAsJsonAsync($"api/assignments/{taskId}/status", new { status = "Accepted" }));
        Is(HttpStatusCode.Forbidden, await team.GetAsync($"api/incidents/{report.IncidentId}/updates"));
        Is(HttpStatusCode.Forbidden, await team.PostAsJsonAsync("api/ai/summarize", new { incidentId = report.IncidentId }));
        var mine = (await team.GetFromJsonAsync<List<AssignmentDto>>("api/assignments/my", ApiFixture.Json))!;
        Assert.DoesNotContain(mine, t => t.AssignmentId == taskId);
    }

    [Fact]
    public async Task Team_member_cant_see_photos_of_another_teams_report()
    {
        var report = await api.SendReportAsync(category: 3); // no task for team 1
        Is(HttpStatusCode.Forbidden, await api.As("team").GetAsync($"api/incidents/{report.IncidentId}/images"));
    }

    [Fact]
    public async Task Team_member_sees_photos_of_their_own_task()
    {
        var report = await api.SendReportAsync();
        await api.InDbAsync(async db =>
        {
            db.Assignments.Add(new Assignment { IncidentId = report.IncidentId, TeamId = 1, AssignedById = api.Login("admin").UserId });
            await db.SaveChangesAsync();
        });
        Is(HttpStatusCode.OK, await api.As("team").GetAsync($"api/incidents/{report.IncidentId}/images"));
    }

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]         // same event: every team must see the child
    [InlineData(false, HttpStatusCode.Forbidden)] // another event: not their job
    public async Task Lost_child_photo_is_for_the_teams_of_the_same_event(bool sameEvent, HttpStatusCode expected)
    {
        var report = await api.SendReportAsync(category: 4);
        await api.InDbAsync(async db =>
        {
            db.LostChildren.Add(new LostChild { IncidentId = report.IncidentId, ChildName = "Test child", Age = 5, Clothes = "red shirt" });
            if (!sameEvent)
            {
                var other = new Event { EventName = "Other", Venue = "X", StartsAt = DateTime.UtcNow, EndsAt = DateTime.UtcNow.AddDays(1), RadiusMeters = 100 };
                db.Events.Add(other);
                await db.SaveChangesAsync();
                db.Incidents.Single(i => i.IncidentId == report.IncidentId).EventId = other.EventId;
            }
            await db.SaveChangesAsync();
        });
        Is(expected, await api.As("team").GetAsync($"api/incidents/{report.IncidentId}/images"));
    }

    // Step 1: EventHero is for every kind of event
    [Fact]
    public async Task Demo_has_5_kinds_of_events_each_with_an_admin_and_a_member_in_every_team()
    {
        var events = (await api.As("visitor").GetFromJsonAsync<List<EventHero.Application.Events.EventDto>>("api/events", ApiFixture.Json))!
            .Where(e => e.EventId <= 5).ToList(); // other tests add their own events
        Assert.Equal(5, events.Select(e => e.Type).Distinct().Count());
        Assert.All(events, e => Assert.Equal(api.Login("admin").UserId, e.AdminUserId));
        await api.InDbAsync(async db =>
        {
            Assert.Equal(40, db.FieldTeams.Count(t => t.EventId <= 5)); // Day 19: 4 departments x 2 groups (A, B) x 5 events
            Assert.False(db.FieldTeams.Any(t => t.EventId <= 5 && !t.Members.Any()));
            Assert.All(db.Zones.Where(z => z.EventId <= 5).Include(z => z.Event).ToList(), z => Assert.InRange(
                EventHero.Application.Common.Geo.DistanceMeters(z.Event!.CenterLatitude, z.Event.CenterLongitude, z.Latitude, z.Longitude), 0, z.Event.RadiusMeters));
            await Task.CompletedTask;
        });
    }

    [Theory]
    [InlineData("Match")]
    [InlineData("Concert")]
    [InlineData("Other")]
    public async Task New_event_keeps_its_type(string type)
    {
        var r = await api.As("super").PostAsJsonAsync("api/events", new
        {
            eventName = "Type test " + type, type, venue = "Somewhere", startsAt = DateTime.UtcNow, endsAt = DateTime.UtcNow.AddDays(1),
            centerLatitude = 25.3, centerLongitude = 51.5, radiusMeters = 500
        });
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        var ev = (await r.Content.ReadFromJsonAsync<EventHero.Application.Events.EventDto>(ApiFixture.Json))!;
        await api.InDbAsync(async db => Assert.Equal(type, (await db.Events.FindAsync(ev.EventId))!.Type.ToString()));
    }

    [Fact]
    public async Task Deactivated_account_cant_log_in()
    {
        var email = Guid.NewGuid().ToString("N") + "@x.test";
        await api.Client().PostAsJsonAsync("api/auth/register",
            new { fullName = "Blocked Visitor", email, phoneNumber = "+974" + Random.Shared.Next(10000000, 99999999), password = ApiFixture.Password });
        await api.InDbAsync(async db =>
        {
            ApplicationUser user = db.Users.Single(u => u.Email == email);
            user.IsActive = false;
            await db.SaveChangesAsync();
        });
        Is(HttpStatusCode.Unauthorized, await api.Client().PostAsJsonAsync("api/auth/login", new { email, password = ApiFixture.Password }));
    }
}
