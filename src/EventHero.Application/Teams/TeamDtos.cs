using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;
using EventHero.Domain.Enums;

namespace EventHero.Application.Teams;

// Create or edit a team
public class SaveTeamRequest
{
    [Required, Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, StringLength(100, MinimumLength = 3)]
    public string TeamName { get; set; } = "";

    // The type of reports the team handles (a category id: 2 = Medical, 1 = Security...)
    [Required, Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    // Where the team stands
    public int? ZoneId { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateTeamStatusRequest
{
    [Required]
    public TeamStatus? Status { get; set; }
}

public class AddTeamMemberRequest
{
    [Required, Range(1, int.MaxValue)]
    public int? UserId { get; set; }
}

public class TeamDto
{
    public int TeamId { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public string TeamName { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public int? ZoneId { get; set; }
    public string? ZoneName { get; set; }
    public TeamStatus Status { get; set; }
    public bool IsActive { get; set; }
    public int MemberCount { get; set; }
}

public class TeamMemberDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public DateTime JoinedAt { get; set; }
}

public interface ITeamService
{
    Task<IList<TeamDto>> GetAllAsync(Caller caller, int? eventId);
    Task<ServiceResult<TeamDto>> GetByIdAsync(Caller caller, int id);
    Task<ServiceResult<TeamDto>> CreateAsync(Caller caller, SaveTeamRequest request);
    Task<ServiceResult<TeamDto>> UpdateAsync(Caller caller, int id, SaveTeamRequest request);
    Task<ServiceResult<TeamDto>> SetStatusAsync(Caller caller, int id, TeamStatus status);
    Task<ServiceResult<IList<TeamMemberDto>>> GetMembersAsync(Caller caller, int id);
    Task<ServiceResult<IList<TeamMemberDto>>> AddMemberAsync(Caller caller, int id, int userId);
    Task<ServiceResult<bool>> RemoveMemberAsync(Caller caller, int id, int userId);
}
