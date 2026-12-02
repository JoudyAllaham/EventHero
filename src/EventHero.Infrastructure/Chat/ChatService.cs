using EventHero.Application.Chat;
using EventHero.Application.Common;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Chat;

// Day 19: who is in the chat of a report:
//  - the visitor who sent it
//  - the Admin of the event (and the Super Admin)
//  - every member of a team that has a task on it (not cancelled)
public class ChatService : IChatService
{
    private readonly EventHeroDbContext _db;

    public ChatService(EventHeroDbContext db) => _db = db;

    public async Task<ServiceResult<IList<ChatMessageDto>>> GetAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<IList<ChatMessageDto>>.NotFound("Report not found.");
        if (!await CanJoinAsync(caller, incident)) return ServiceResult<IList<ChatMessageDto>>.Forbidden("You are not in the chat of this report.");

        var rows = await _db.ReportMessages.Where(m => m.IncidentId == incidentId)
            .OrderBy(m => m.CreatedAt).Take(200).ToListAsync();
        var names = await NamesAsync(incident, rows.Select(m => m.UserId).Distinct().ToList());
        return ServiceResult<IList<ChatMessageDto>>.Ok(rows.Select(m => ToDto(m, names)).ToList());
    }

    public async Task<ServiceResult<(ChatMessageDto Message, IList<int> SendTo)>> SendAsync(Caller caller, int incidentId, SendMessageRequest request)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<(ChatMessageDto, IList<int>)>.NotFound("Report not found.");
        if (!await CanJoinAsync(caller, incident)) return ServiceResult<(ChatMessageDto, IList<int>)>.Forbidden("You are not in the chat of this report.");
        if (incident.Status is IncidentStatus.Closed or IncidentStatus.Rejected)
            return ServiceResult<(ChatMessageDto, IList<int>)>.Fail("This report is closed, so its chat is closed too.");

        var text = (request.Text ?? "").Trim();
        if (text.Length == 0) return ServiceResult<(ChatMessageDto, IList<int>)>.Fail("Write a message first.");
        if (text.Length > 500) text = text[..500];

        var message = new ReportMessage { IncidentId = incidentId, UserId = caller.UserId, Text = text, CreatedAt = DateTime.UtcNow };
        _db.ReportMessages.Add(message);
        await _db.SaveChangesAsync();

        var names = await NamesAsync(incident, [caller.UserId]);
        var members = await MembersAsync(incident);
        return ServiceResult<(ChatMessageDto, IList<int>)>.Ok((ToDto(message, names), members));
    }

    // ---------- helpers ----------

    private async Task<bool> CanJoinAsync(Caller caller, Incident incident) =>
        incident.ReporterId == caller.UserId
        || caller.IsSuperAdmin
        || (caller.IsAdmin && incident.Event!.AdminUserId == caller.UserId)
        || await TeamMemberIds(incident.IncidentId).AnyAsync(id => id == caller.UserId);

    private IQueryable<int> TeamMemberIds(int incidentId) =>
        from a in _db.Assignments
        where a.IncidentId == incidentId && a.Status != AssignmentStatus.Cancelled
        join m in _db.TeamMembers on a.TeamId equals m.TeamId
        select m.UserId;

    // Everyone who gets the new message live (the Super Admins see it when they open the report)
    private async Task<IList<int>> MembersAsync(Incident incident)
    {
        var ids = await TeamMemberIds(incident.IncidentId).ToListAsync();
        ids.Add(incident.ReporterId);
        if (incident.Event?.AdminUserId is int admin) ids.Add(admin);
        return ids.Distinct().ToList();
    }

    // How each writer shows in the chat
    private async Task<Dictionary<int, (string From, string Role)>> NamesAsync(Incident incident, IList<int> userIds)
    {
        var teams = await (from a in _db.Assignments
                           where a.IncidentId == incident.IncidentId
                           join m in _db.TeamMembers on a.TeamId equals m.TeamId
                           select new { m.UserId, a.Team!.TeamName }).ToListAsync();
        var people = await _db.Users.Where(u => userIds.Contains(u.Id)).Select(u => new { u.Id, u.FullName }).ToListAsync();

        var map = new Dictionary<int, (string, string)>();
        foreach (var id in userIds)
        {
            var first = (people.FirstOrDefault(p => p.Id == id)?.FullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (id == incident.ReporterId) map[id] = ((first ?? "Visitor") + " (sent the report)", "Visitor");
            else if (teams.FirstOrDefault(t => t.UserId == id) is { } team) map[id] = ((first != null ? first + ", " : "") + team.TeamName, "Team");
            else map[id] = ((first != null ? first + ", " : "") + "Control room", "Admin");
        }
        return map;
    }

    private static ChatMessageDto ToDto(ReportMessage m, Dictionary<int, (string From, string Role)> names) => new()
    {
        MessageId = m.MessageId,
        IncidentId = m.IncidentId,
        UserId = m.UserId,
        From = names.TryGetValue(m.UserId, out var n) ? n.From : "Someone",
        Role = names.TryGetValue(m.UserId, out var r) ? r.Role : "Admin",
        Text = m.Text,
        CreatedAt = m.CreatedAt
    };
}
