using EventHero.Application.Common;
using EventHero.Application.Teams;
using EventHero.Domain.Constants;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Teams;

public class TeamService : ITeamService
{
    private readonly EventHeroDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public TeamService(EventHeroDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    // ---------- Teams ----------

    public async Task<IList<TeamDto>> GetAllAsync(Caller caller, int? eventId)
    {
        var query = VisibleTo(caller);
        if (eventId.HasValue) query = query.Where(t => t.EventId == eventId);
        return await Project(query.OrderBy(t => t.TeamName)).ToListAsync();
    }

    public async Task<ServiceResult<TeamDto>> GetByIdAsync(Caller caller, int id)
    {
        var dto = await Project(VisibleTo(caller).Where(t => t.TeamId == id)).FirstOrDefaultAsync();
        return dto == null ? ServiceResult<TeamDto>.NotFound("Team not found.") : ServiceResult<TeamDto>.Ok(dto);
    }

    public async Task<ServiceResult<TeamDto>> CreateAsync(Caller caller, SaveTeamRequest request)
    {
        var error = await CheckAsync(caller, request, teamId: null);
        if (error != null) return error;

        var team = new FieldTeam();
        Copy(request, team);
        _db.FieldTeams.Add(team);
        await _db.SaveChangesAsync();
        return await GetByIdAsync(caller, team.TeamId);
    }

    public async Task<ServiceResult<TeamDto>> UpdateAsync(Caller caller, int id, SaveTeamRequest request)
    {
        var team = await _db.FieldTeams.FindAsync(id);
        if (team == null) return ServiceResult<TeamDto>.NotFound("Team not found.");
        if (team.EventId != request.EventId) return ServiceResult<TeamDto>.Fail("A team can't move to another event.");

        var error = await CheckAsync(caller, request, id);
        if (error != null) return error;

        Copy(request, team);
        await _db.SaveChangesAsync();
        return await GetByIdAsync(caller, id);
    }

    // Available / Busy / OffDuty
    public async Task<ServiceResult<TeamDto>> SetStatusAsync(Caller caller, int id, TeamStatus status)
    {
        var team = await _db.FieldTeams.Include(t => t.Event).FirstOrDefaultAsync(t => t.TeamId == id);
        if (team == null) return ServiceResult<TeamDto>.NotFound("Team not found.");
        if (!CanManage(caller, team.Event!)) return ServiceResult<TeamDto>.Forbidden("Only the Admin of this event can manage its teams.");

        team.Status = status;
        await _db.SaveChangesAsync();
        return await GetByIdAsync(caller, id);
    }

    // ---------- Members ----------

    public async Task<ServiceResult<IList<TeamMemberDto>>> GetMembersAsync(Caller caller, int id)
    {
        if (!await VisibleTo(caller).AnyAsync(t => t.TeamId == id))
            return ServiceResult<IList<TeamMemberDto>>.NotFound("Team not found.");

        var members = await (from m in _db.TeamMembers
                             join u in _db.Users on m.UserId equals u.Id
                             where m.TeamId == id
                             orderby u.FullName
                             select new TeamMemberDto
                             {
                                 UserId = u.Id,
                                 FullName = u.FullName,
                                 Email = u.Email ?? "",
                                 PhoneNumber = u.PhoneNumber,
                                 JoinedAt = m.JoinedAt
                             }).ToListAsync();
        return ServiceResult<IList<TeamMemberDto>>.Ok(members);
    }

    public async Task<ServiceResult<IList<TeamMemberDto>>> AddMemberAsync(Caller caller, int id, int userId)
    {
        var team = await _db.FieldTeams.Include(t => t.Event).FirstOrDefaultAsync(t => t.TeamId == id);
        if (team == null) return ServiceResult<IList<TeamMemberDto>>.NotFound("Team not found.");
        if (!CanManage(caller, team.Event!)) return ServiceResult<IList<TeamMemberDto>>.Forbidden("Only the Admin of this event can manage its teams.");

        // Only an active account with the FieldTeam role can join a team
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user == null || !user.IsActive || !await _users.IsInRoleAsync(user, Roles.FieldTeam))
            return ServiceResult<IList<TeamMemberDto>>.Fail("This user is not an active Field Team member.");

        if (await _db.TeamMembers.AnyAsync(m => m.TeamId == id && m.UserId == userId))
            return ServiceResult<IList<TeamMemberDto>>.Fail("This user is already in the team.");

        _db.TeamMembers.Add(new TeamMember { TeamId = id, UserId = userId });
        await _db.SaveChangesAsync();
        return await GetMembersAsync(caller, id);
    }

    public async Task<ServiceResult<bool>> RemoveMemberAsync(Caller caller, int id, int userId)
    {
        var team = await _db.FieldTeams.Include(t => t.Event).FirstOrDefaultAsync(t => t.TeamId == id);
        if (team == null) return ServiceResult<bool>.NotFound("Team not found.");
        if (!CanManage(caller, team.Event!)) return ServiceResult<bool>.Forbidden("Only the Admin of this event can manage its teams.");

        var member = await _db.TeamMembers.FindAsync(id, userId);
        if (member == null) return ServiceResult<bool>.NotFound("This user is not in the team.");

        _db.TeamMembers.Remove(member);
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    // ---------- rules ----------

    private async Task<ServiceResult<TeamDto>?> CheckAsync(Caller caller, SaveTeamRequest r, int? teamId)
    {
        var ev = await _db.Events.FindAsync(r.EventId);
        if (ev == null) return ServiceResult<TeamDto>.NotFound("Event not found.");
        if (!CanManage(caller, ev)) return ServiceResult<TeamDto>.Forbidden("Only the Admin of this event can manage its teams.");

        if (!await _db.Categories.AnyAsync(c => c.CategoryId == r.CategoryId && c.IsActive))
            return ServiceResult<TeamDto>.Fail("Category not found.");

        if (r.ZoneId.HasValue && !await _db.Zones.AnyAsync(z => z.ZoneId == r.ZoneId && z.EventId == r.EventId))
            return ServiceResult<TeamDto>.Fail("This zone is not part of the event.");

        var name = r.TeamName.Trim();
        if (await _db.FieldTeams.AnyAsync(t => t.EventId == r.EventId && t.TeamName == name && t.TeamId != teamId))
            return ServiceResult<TeamDto>.Fail("A team with this name already exists in this event.");

        return null;
    }

    // The Super Admin, or the Admin who runs this event
    private static bool CanManage(Caller caller, Event ev) =>
        caller.IsSuperAdmin || (caller.IsAdmin && ev.AdminUserId == caller.UserId);

    private IQueryable<FieldTeam> VisibleTo(Caller caller) =>
        caller.IsSuperAdmin
            ? _db.FieldTeams
            : _db.FieldTeams.Where(t => t.Event!.AdminUserId == caller.UserId);

    private static void Copy(SaveTeamRequest r, FieldTeam t)
    {
        t.EventId = r.EventId;
        t.TeamName = r.TeamName.Trim();
        t.CategoryId = r.CategoryId;
        t.ZoneId = r.ZoneId;
        t.IsActive = r.IsActive;
    }

    private static IQueryable<TeamDto> Project(IQueryable<FieldTeam> query) =>
        query.Select(t => new TeamDto
        {
            TeamId = t.TeamId,
            EventId = t.EventId,
            EventName = t.Event!.EventName,
            TeamName = t.TeamName,
            CategoryId = t.CategoryId,
            CategoryName = t.Category!.CategoryName,
            ZoneId = t.ZoneId,
            ZoneName = t.Zone != null ? t.Zone.ZoneName : null,
            Status = t.Status,
            IsActive = t.IsActive,
            MemberCount = t.Members.Count
        });
}
