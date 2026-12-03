using EventHero.Application.Assignments;
using EventHero.Application.Common;
using EventHero.Application.Incidents;
using EventHero.Application.Reviews;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Incidents;
using EventHero.Infrastructure.Reviews;
using EventHero.Infrastructure.Teams;
using EventHero.Infrastructure.Trust;

namespace EventHero.Tests;

// Day 19: check-then-fix, fake reports and strikes, departments, trust score and team reviews
public class Day19Tests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly Caller _admin = new(TestDb.AdminId, IsAdmin: true, IsSuperAdmin: false);
    private readonly Caller _medic = new(TestDb.MedicId, false, false, IsFieldTeam: true);
    private readonly Caller _visitor = new(TestDb.VisitorId, false, false);

    public void Dispose() => _t.Dispose();

    // Team 1 (Medical, with the medic as member) goes to CHECK a cleaning report: any department can check
    private async Task<AssignmentDto> SendCheckAsync(Incident i) =>
        (await new AssignmentService(_t.Db).CreateAsync(_admin,
            new CreateAssignmentRequest { IncidentId = i.IncidentId, TeamId = 1, Kind = AssignmentKind.Check })).Value!;

    [Fact]
    public async Task Fake_check_rejects_the_report_gives_a_strike_and_frees_the_group()
    {
        var i = _t.Add();
        var check = await SendCheckAsync(i);
        Assert.Equal(IncidentStatus.New, i.Status); // a check does not change the report
        Assert.Equal(TeamStatus.Busy, _t.Db.FieldTeams.Find(1)!.Status);

        var r = await new AssignmentService(_t.Db).AnswerCheckAsync(_medic, check.AssignmentId, new CheckAnswerRequest { IsReal = false });
        Assert.True(r.Succeeded, r.Error);
        Assert.Equal(IncidentStatus.Rejected, i.Status);
        Assert.Equal(1, _t.Db.Users.Find(TestDb.VisitorId)!.StrikeCount);
        Assert.False(_t.Db.Users.Find(TestDb.VisitorId)!.IsActive); // a false report blocks the account at once
        Assert.Equal(TeamStatus.Available, _t.Db.FieldTeams.Find(1)!.Status);
    }

    [Fact]
    public async Task Real_check_approves_a_new_report()
    {
        var i = _t.Add();
        var check = await SendCheckAsync(i);
        Assert.True((await new AssignmentService(_t.Db).AnswerCheckAsync(_medic, check.AssignmentId, new CheckAnswerRequest { IsReal = true })).Succeeded);
        Assert.Equal(IncidentStatus.Approved, i.Status);
        Assert.Contains(_t.Db.ReportUpdates, u => u.IncidentId == i.IncidentId && u.NewStatus == "CheckReal");
    }

    [Fact]
    public async Task Only_one_open_check_per_report()
    {
        var i = _t.Add();
        await SendCheckAsync(i);
        _t.Db.TeamMembers.Add(new TeamMember { TeamId = 2, UserId = TestDb.MedicId });
        _t.Db.SaveChanges();
        var second = await new AssignmentService(_t.Db).CreateAsync(_admin,
            new CreateAssignmentRequest { IncidentId = i.IncidentId, TeamId = 2, Kind = AssignmentKind.Check });
        Assert.False(second.Succeeded);
    }

    [Fact]
    public async Task Check_task_walks_to_the_spot_but_cant_be_resolved()
    {
        var check = await SendCheckAsync(_t.Add());
        var svc = new AssignmentService(_t.Db);
        foreach (var s in new[] { AssignmentStatus.Accepted, AssignmentStatus.OnTheWay, AssignmentStatus.Arrived })
            Assert.True((await svc.UpdateStatusAsync(_medic, check.AssignmentId, new UpdateAssignmentStatusRequest { Status = s })).Succeeded);
        var r = await svc.UpdateStatusAsync(_medic, check.AssignmentId, new UpdateAssignmentStatusRequest { Status = AssignmentStatus.Resolved });
        Assert.False(r.Succeeded); // at the spot it answers Real or Fake instead
    }

    [Fact]
    public async Task Fire_reports_go_to_security_groups()
    {
        var list = (await new AssignmentService(_t.Db).SuggestTeamsAsync(_admin, _t.Add(category: 6).IncidentId)).Value!;
        Assert.NotEmpty(list);
        Assert.All(list, t => Assert.Equal("Security", t.CategoryName));
    }

    [Fact]
    public async Task Three_fake_reports_block_the_account()
    {
        var service = new IncidentService(_t.Db);
        for (var n = 0; n < 3; n++)
        {
            var r = await service.UpdateStatusAsync(_admin, _t.Add().IncidentId,
                new UpdateIncidentStatusRequest { Status = IncidentStatus.Rejected, IsFake = true });
            Assert.True(r.Succeeded, r.Error);
        }
        var user = _t.Db.Users.Find(TestDb.VisitorId)!;
        Assert.Equal(3, user.StrikeCount);
        Assert.False(user.IsActive);
    }

    [Fact]
    public async Task Live_photo_and_other_reports_raise_the_trust()
    {
        var i = _t.Add();
        var before = (await new TrustService(_t.Db).GetAsync(_admin, i.IncidentId)).Value!.Score;

        _t.Db.IncidentImages.Add(new IncidentImage { IncidentId = i.IncidentId, FilePath = "x.jpg", UploadedById = TestDb.VisitorId, IsLivePhoto = true });
        var other = _t.Add(meters: 30);
        other.ReporterId = TestDb.AdminId; // someone else saw it too
        _t.Db.SaveChanges();

        var after = (await new TrustService(_t.Db).GetAsync(_admin, i.IncidentId)).Value!;
        Assert.True(after.Score > before);
        Assert.Contains(after.Signals, s => s.Text.StartsWith("Live photo"));
        Assert.Contains(after.Signals, s => s.Text.Contains("reported the same thing"));
    }

    [Fact]
    public async Task Visitor_rates_the_team_once_and_only_after_it_is_resolved()
    {
        var i = _t.Add(category: 2);
        var reviews = new ReviewService(_t.Db);
        var request = new CreateReviewRequest { Stars = 5, Comment = "Fast and kind" };

        Assert.False((await reviews.CreateAsync(_visitor, i.IncidentId, request)).Succeeded); // not resolved yet

        _t.Db.Assignments.Add(new Assignment { IncidentId = i.IncidentId, TeamId = 1, AssignedById = TestDb.AdminId,
            Status = AssignmentStatus.Resolved, CompletedAt = DateTime.UtcNow });
        i.Status = IncidentStatus.Resolved;
        _t.Db.SaveChanges();

        var first = await reviews.CreateAsync(_visitor, i.IncidentId, request);
        Assert.True(first.Succeeded, first.Error);
        Assert.Equal(1, first.Value!.TeamId);
        Assert.False((await reviews.CreateAsync(_visitor, i.IncidentId, request)).Succeeded); // only once

        var ev = (await reviews.GetForEventAsync(1)).Value!;
        Assert.Equal(1, ev.Count);
        Assert.Equal(5, ev.Average);
    }
}
