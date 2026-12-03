using EventHero.Application.Ai;
using EventHero.Application.Analytics;
using EventHero.Application.Assignments;
using EventHero.Application.Common;
using EventHero.Application.Incidents;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Ai;
using EventHero.Infrastructure.Analytics;
using EventHero.Infrastructure.Incidents;
using EventHero.Infrastructure.Teams;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventHero.Tests;

// Day 18, part 1: the rules inside the services
public class RulesTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly Caller _admin = new(TestDb.AdminId, IsAdmin: true, IsSuperAdmin: false);
    private readonly Caller _medic = new(TestDb.MedicId, false, false, IsFieldTeam: true);

    public void Dispose() => _t.Dispose();

    private static CreateIncidentRequest Report(int category, double lat = TestDb.Lat) => new()
    {
        EventId = 1, Title = "A test report", Description = "Something happened here", CategoryId = category, Latitude = lat, Longitude = TestDb.Lng
    };

    // ---------- priority ----------

    [Theory]
    [InlineData(4, IncidentPriority.Critical)] // Lost Person
    [InlineData(2, IncidentPriority.High)]     // Medical
    [InlineData(6, IncidentPriority.High)]     // Fire or Smoke
    [InlineData(3, IncidentPriority.Medium)]   // Cleaning
    public async Task First_priority_comes_from_the_category(int category, IncidentPriority expected)
    {
        var r = await new IncidentService(_t.Db).CreateAsync(TestDb.VisitorId, Report(category));
        Assert.True(r.Succeeded, r.Error);
        Assert.Equal(expected, r.Value!.Priority);
        Assert.Matches(@"^EH-\d{4}-\d{5}$", r.Value.ReferenceNumber);
    }

    [Fact]
    public async Task Sos_report_is_always_critical()
    {
        var sos = Report(3); // Cleaning would start as Medium
        sos.IsSos = true;
        var r = await new IncidentService(_t.Db).CreateAsync(TestDb.VisitorId, sos);
        Assert.True(r.Succeeded, r.Error);
        Assert.Equal(IncidentPriority.Critical, r.Value!.Priority);
    }

    [Fact]
    public async Task Report_outside_the_event_area_is_refused()
    {
        var r = await new IncidentService(_t.Db).CreateAsync(TestDb.VisitorId, Report(2, TestDb.Lat + 1));
        Assert.Equal(ServiceError.BadRequest, r.ErrorType);
    }

    [Fact]
    public async Task Report_after_the_event_is_refused()
    {
        _t.Db.Events.Find(1)!.EndsAt = DateTime.UtcNow.AddMinutes(-1);
        _t.Db.SaveChanges();
        Assert.False((await new IncidentService(_t.Db).CreateAsync(TestDb.VisitorId, Report(2))).Succeeded);
    }

    [Theory]
    [InlineData(IncidentStatus.New, IncidentStatus.Approved, true)]
    [InlineData(IncidentStatus.Approved, IncidentStatus.New, false)]
    [InlineData(IncidentStatus.New, IncidentStatus.Rejected, true)]
    [InlineData(IncidentStatus.InProgress, IncidentStatus.Rejected, false)]
    [InlineData(IncidentStatus.Closed, IncidentStatus.Resolved, false)]
    public async Task Status_only_moves_forward(IncidentStatus from, IncidentStatus to, bool allowed)
    {
        var i = _t.Add(status: from);
        var r = await new IncidentService(_t.Db).UpdateStatusAsync(_admin, i.IncidentId, new UpdateIncidentStatusRequest { Status = to });
        Assert.Equal(allowed, r.Succeeded);
    }

    [Fact]
    public async Task Another_events_admin_cant_change_the_priority()
    {
        var i = _t.Add();
        var r = await new IncidentService(_t.Db).UpdatePriorityAsync(new Caller(99, true, false), i.IncidentId,
            new UpdateIncidentPriorityRequest { Priority = IncidentPriority.Low });
        Assert.Equal(ServiceError.Forbidden, r.ErrorType);
    }

    // ---------- AI answers are checked ----------

    private AiAnalysisService Ai(FakeAi ai) => new(_t.Db, ai, NullLogger<AiAnalysisService>.Instance);

    [Fact]
    public async Task Ai_category_that_is_not_ours_is_refused()
    {
        var r = await Ai(new FakeAi { Category = "Aliens" }).ClassifyAsync(_admin, _t.Add().IncidentId);
        Assert.False(r.Succeeded);
        Assert.Empty(_t.Db.AiAnalyses);
    }

    [Theory]
    [InlineData("Urgent!!")]
    [InlineData("7")]
    public async Task Ai_priority_that_is_not_ours_is_refused(string answer) =>
        Assert.False((await Ai(new FakeAi { Priority = answer }).PrioritizeAsync(_admin, _t.Add().IncidentId)).Succeeded);

    [Fact]
    public async Task Accepting_the_ai_priority_changes_the_report_once()
    {
        var i = _t.Add();
        var ai = Ai(new FakeAi { Priority = "Critical" });
        var tip = (await ai.PrioritizeAsync(_admin, i.IncidentId)).Value!;
        Assert.Equal(IncidentPriority.Medium, i.Priority); // only a suggestion until the Admin decides

        Assert.True((await ai.DecideAsync(_admin, tip.AnalysisId, true, null)).Succeeded);
        Assert.Equal(IncidentPriority.Critical, i.Priority);
        Assert.False((await ai.DecideAsync(_admin, tip.AnalysisId, true, null)).Succeeded); // already decided
    }

    [Fact]
    public async Task Admin_can_override_the_ai_priority()
    {
        var i = _t.Add();
        var ai = Ai(new FakeAi { Priority = "Critical" });
        var tip = (await ai.PrioritizeAsync(_admin, i.IncidentId)).Value!;
        await ai.DecideAsync(_admin, tip.AnalysisId, false, IncidentPriority.Low);
        Assert.Equal(IncidentPriority.Low, i.Priority);
    }

    [Fact]
    public async Task Summary_uses_the_fallback_when_the_ai_is_down()
    {
        var i = _t.Add(new string('a', 100) + "THE END");
        var r = (await Ai(new FakeAi()).SummarizeAsync(_admin, i.IncidentId)).Value!;
        Assert.False(r.FromAi);
        Assert.EndsWith("(AI unavailable)", r.Summary);
        Assert.DoesNotContain("THE END", r.Summary);
    }

    [Fact]
    public async Task Team_without_this_task_cant_read_the_summary() =>
        Assert.Equal(ServiceError.Forbidden, (await Ai(new FakeAi()).SummarizeAsync(_medic, _t.Add().IncidentId)).ErrorType);

    // ---------- duplicates ----------

    [Theory]
    [InlineData(3, 20, 10, 1)]   // near, recent, same type -> found
    [InlineData(3, 150, 10, 0)]  // more than 100 m away
    [InlineData(3, 20, 45, 0)]   // more than 30 minutes ago
    [InlineData(2, 20, 10, 0)]   // another type
    public async Task Duplicates_are_near_recent_and_the_same_type(int category, double meters, int minutes, int expected)
    {
        _t.Add(category: category, meters: meters, minutesAgo: minutes);
        var r = await new DuplicateService(_t.Db, new FakeAi { Similarity = 0.9 }).FindAsync(_admin, _t.Add().IncidentId);
        Assert.Equal(expected, r.Value!.Candidates.Count);
        Assert.All(r.Value.Candidates, c => Assert.True(c.IsLikelyDuplicate));
    }

    [Fact]
    public async Task Duplicates_compare_words_when_the_ai_is_down()
    {
        _t.Add();
        var r = await new DuplicateService(_t.Db, new FakeAi()).FindAsync(_admin, _t.Add().IncidentId);
        Assert.Equal("Text match", r.Value!.Method);
        Assert.Equal(1, Assert.Single(r.Value.Candidates).Similarity);
    }

    [Fact]
    public async Task Merge_closes_the_copy_and_keeps_the_main_report()
    {
        var main = _t.Add();
        var copy = _t.Add();
        Assert.True((await new DuplicateService(_t.Db, new FakeAi()).MergeAsync(_admin, copy.IncidentId, main.IncidentId)).Succeeded);
        Assert.Equal(IncidentStatus.Rejected, copy.Status);
        Assert.Equal(main.IncidentId, copy.DuplicateOfIncidentId);
        Assert.Equal(IncidentStatus.New, main.Status);
    }

    // ---------- teams ----------

    [Fact]
    public async Task Nearest_free_team_is_first_and_busy_teams_are_hidden()
    {
        _t.Db.FieldTeams.Add(new() { EventId = 1, TeamName = "Near", CategoryId = 2, ZoneId = 4 });
        _t.Db.FieldTeams.Add(new() { EventId = 1, TeamName = "Busy", CategoryId = 2, ZoneId = 4, Status = TeamStatus.Busy });
        var zone = _t.Db.Zones.Find(4)!;
        var i = _t.Add(category: 2);
        (i.Latitude, i.Longitude) = (zone.Latitude, zone.Longitude);
        _t.Db.SaveChanges();

        var list = (await new AssignmentService(_t.Db).SuggestTeamsAsync(_admin, i.IncidentId)).Value!;
        Assert.Equal("Near", list[0].TeamName);
        Assert.Equal(0, list[0].DistanceMeters);
        Assert.DoesNotContain(list, t => t.TeamName == "Busy");
    }

    [Fact]
    public async Task Team_without_members_cant_get_a_task() =>
        Assert.False((await new AssignmentService(_t.Db).CreateAsync(_admin,
            new CreateAssignmentRequest { IncidentId = _t.Add().IncidentId, TeamId = 3 })).Succeeded);

    [Fact]
    public async Task Task_goes_step_by_step_and_frees_the_team()
    {
        var service = new AssignmentService(_t.Db);
        var i = _t.Add(category: 2);
        var task = (await service.CreateAsync(_admin, new CreateAssignmentRequest { IncidentId = i.IncidentId, TeamId = 1 })).Value!;
        Assert.Equal(TeamStatus.Busy, _t.Db.FieldTeams.Find(1)!.Status);

        Task<ServiceResult<AssignmentDto>> Step(AssignmentStatus s) =>
            service.UpdateStatusAsync(_medic, task.AssignmentId, new UpdateAssignmentStatusRequest { Status = s });

        Assert.False((await Step(AssignmentStatus.Resolved)).Succeeded); // can't jump
        foreach (var s in new[] { AssignmentStatus.Accepted, AssignmentStatus.OnTheWay, AssignmentStatus.Arrived, AssignmentStatus.Resolved })
            Assert.True((await Step(s)).Succeeded);

        Assert.Equal(IncidentStatus.Resolved, i.Status);
        Assert.Equal(TeamStatus.Available, _t.Db.FieldTeams.Find(1)!.Status);
        Assert.Equal(5, _t.Db.ReportUpdates.Count(u => u.IncidentId == i.IncidentId)); // assigned + 4 steps
        Assert.Equal(5, _t.Db.AuditLogs.Count());
    }

    // ---------- numbers and files ----------

    [Fact]
    public void Distance_is_in_meters() => Assert.InRange(Geo.DistanceMeters(25, 51, 26, 51), 111_000, 111_400);

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("=1+1", "'=1+1")]
    [InlineData(null, "")]
    public void Csv_cells_are_safe(string? value, string expected) => Assert.Equal(expected, CsvCell.Safe(value));

    [Fact]
    public void Team_times_are_averages_and_empty_without_data()
    {
        var t0 = new DateTime(2026, 1, 1, 10, 0, 0);
        var t = AnalyticsCalculator.Team(1, "A", [new(1, t0, t0.AddMinutes(4), t0.AddMinutes(20)), new(1, t0, t0.AddMinutes(6), null)]);
        Assert.Equal(5, t.AvgResponseMinutes);
        Assert.Equal(20, t.AvgResolveMinutes);
        Assert.Null(AnalyticsCalculator.Team(1, "B", []).AvgResponseMinutes);
    }

    [Fact]
    public async Task Analytics_adds_up_and_the_files_are_made()
    {
        _t.Add(status: IncidentStatus.Resolved);
        _t.Add(status: IncidentStatus.Rejected);
        _t.Add();
        var service = new AnalyticsService(_t.Db);

        var a = (await service.GetAsync(_admin, 1)).Value!;
        Assert.Equal((3, 1, 1, 1), (a.Total, a.Resolved, a.Unresolved, a.Rejected));
        Assert.Equal(3, a.ByHour.Sum(h => h.Count));

        var csv = System.Text.Encoding.UTF8.GetString((await service.ExportAsync(_admin, 1, "csv")).Value!.Content);
        Assert.Equal(4, csv.Trim().Split("\r\n").Length); // title line + 3 reports
        Assert.StartsWith("%PDF", System.Text.Encoding.Latin1.GetString((await service.ExportAsync(_admin, 1, "pdf")).Value!.Content));
        Assert.Equal(ServiceError.BadRequest, (await service.ExportAsync(_admin, 1, "exe")).ErrorType);
        Assert.Equal(ServiceError.Forbidden, (await service.ExportAsync(new Caller(99, true, false), 1, "csv")).ErrorType);
    }
}
