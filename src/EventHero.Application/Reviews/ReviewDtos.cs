using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;

namespace EventHero.Application.Reviews;

// Day 19: the visitor rates the team after the report is resolved
public class CreateReviewRequest
{
    [Required, Range(1, 5, ErrorMessage = "Choose 1 to 5 stars.")]
    public int? Stars { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }
}

public class ReviewDto
{
    public int ReviewId { get; set; }
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public int TeamId { get; set; }
    public string TeamName { get; set; } = "";
    public string ReviewerName { get; set; } = "";
    public int Stars { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

// All the reviews of one event: the average and each team's average
public class EventReviewsDto
{
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public int Count { get; set; }
    public double Average { get; set; }
    public IList<TeamRatingDto> Teams { get; set; } = [];
    public IList<ReviewDto> Latest { get; set; } = [];
}

public class TeamRatingDto
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = "";
    public int Count { get; set; }
    public double Average { get; set; }
}

public interface IReviewService
{
    // The visitor who sent the report, once it is resolved, one time only
    Task<ServiceResult<ReviewDto>> CreateAsync(Caller caller, int incidentId, CreateReviewRequest request);

    // The review of one report (or null)
    Task<ServiceResult<ReviewDto?>> GetForIncidentAsync(Caller caller, int incidentId);

    // Everyone who is logged in can read an event's reviews
    Task<ServiceResult<EventReviewsDto>> GetForEventAsync(int eventId);
}
