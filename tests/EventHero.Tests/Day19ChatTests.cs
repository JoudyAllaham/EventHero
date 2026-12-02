using EventHero.Application.Assignments;
using EventHero.Application.Chat;
using EventHero.Application.Common;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Chat;
using EventHero.Infrastructure.Teams;

namespace EventHero.Tests;

// Day 19 (2): the group chat of a report, "the team is coming", and who did each step of the story
public class Day19ChatTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly Caller _admin = new(TestDb.AdminId, IsAdmin: true, IsSuperAdmin: false);
    private readonly Caller _medic = new(TestDb.MedicId, false, false, IsFieldTeam: true);
    private readonly Caller _visitor = new(TestDb.VisitorId, false, false);

    public void Dispose() => _t.Dispose();

    private async Task<AssignmentDto> SendFixAsync(int incidentId) =>
        (await new AssignmentService(_t.Db).CreateAsync(_admin, new CreateAssignmentRequest { IncidentId = incidentId, TeamId = 1 })).Value!;

    [Fact]
    public async Task Team_joins_the_chat_only_after_it_gets_the_task()
    {
        var i = _t.Add();
        var chat = new ChatService(_t.Db);

        var first = await chat.SendAsync(_visitor, i.IncidentId, new SendMessageRequest { Text = "It is near gate 2" });
        Assert.True(first.Succeeded, first.Error);
        Assert.Equal("Visitor", first.Value.Message.Role);
        Assert.Contains(TestDb.AdminId, first.Value.SendTo);          // the control room gets it live
        Assert.DoesNotContain(TestDb.MedicId, first.Value.SendTo);    // no team yet

        Assert.Equal(ServiceError.Forbidden, (await chat.GetAsync(_medic, i.IncidentId)).ErrorType);

        await SendFixAsync(i.IncidentId);
        var read = await chat.GetAsync(_medic, i.IncidentId);
        Assert.True(read.Succeeded, read.Error);
        Assert.Single(read.Value!);

        var reply = await chat.SendAsync(_medic, i.IncidentId, new SendMessageRequest { Text = "We are coming" });
        Assert.Equal("Team", reply.Value.Message.Role);
        Assert.Contains(TestDb.VisitorId, reply.Value.SendTo);
    }

    [Fact]
    public async Task Closed_report_chat_is_read_only()
    {
        var i = _t.Add(status: IncidentStatus.Closed);
        var r = await new ChatService(_t.Db).SendAsync(_visitor, i.IncidentId, new SendMessageRequest { Text = "Hello?" });
        Assert.False(r.Succeeded);
    }

    [Fact]
    public async Task Visitor_sees_how_far_the_team_is()
    {
        var i = _t.Add();
        var task = await SendFixAsync(i.IncidentId);
        var service = new AssignmentService(_t.Db);

        // No place sent yet: the team is shown, without a distance
        var before = (await service.GetTeamLocationAsync(_visitor, i.IncidentId)).Value!;
        Assert.Null(before.Meters);

        // The team's phone is 400 m north of the report
        var sent = await service.UpdateLocationAsync(_medic, task.AssignmentId,
            new TeamLocationRequest { Latitude = TestDb.Lat + 400 / 111_195.0, Longitude = TestDb.Lng });
        Assert.True(sent.Succeeded, sent.Error);

        var now = (await service.GetTeamLocationAsync(_visitor, i.IncidentId)).Value!;
        Assert.InRange(now.Meters!.Value, 390, 410);
        Assert.Equal(5, now.Minutes); // 400 m / 80 m a minute

        // Someone who is not on the team can't move it
        Assert.False((await service.UpdateLocationAsync(_visitor, task.AssignmentId,
            new TeamLocationRequest { Latitude = TestDb.Lat, Longitude = TestDb.Lng })).Succeeded);
    }

    [Fact]
    public async Task Story_says_who_did_each_step()
    {
        var i = _t.Add();
        await SendFixAsync(i.IncidentId);
        var story = (await new AssignmentService(_t.Db).GetUpdatesAsync(_visitor, i.IncidentId)).Value!;
        Assert.Contains(story, u => u.NewStatus == "Assigned" && u.By == "Control room");
    }
}
