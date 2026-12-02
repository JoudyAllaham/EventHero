using EventHero.Application.Common;
using EventHero.Application.Reviews;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Reviews;

// Day 19: the visitor rates the team that solved their report (1-5 stars + a short review)
public class ReviewService : IReviewService
{
    private readonly EventHeroDbContext _db;

    public ReviewService(EventHeroDbContext db) => _db = db;

    public async Task<ServiceResult<ReviewDto>> CreateAsync(Caller caller, int incidentId, CreateReviewRequest request)
    {
        var r = await _db.Incidents.FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (r == null) return ServiceResult<ReviewDto>.NotFound("Incident not found.");
        if (r.ReporterId != caller.UserId) return ServiceResult<ReviewDto>.Forbidden("Only the visitor who sent the report can rate it.");
        if (r.Status is not (IncidentStatus.Resolved or IncidentStatus.Closed))
            return ServiceResult<ReviewDto>.Fail("You can rate the team once the report is resolved.");
        if (await _db.TeamReviews.AnyAsync(x => x.IncidentId == incidentId))
            return ServiceResult<ReviewDto>.Fail("You already rated this report. Thank you!");

        // The group that fixed it (the last finished Fix task)
        var teamId = await _db.Assignments
            .Where(a => a.IncidentId == incidentId && a.Kind == AssignmentKind.Fix && a.Status == AssignmentStatus.Resolved)
            .OrderByDescending(a => a.CompletedAt).Select(a => (int?)a.TeamId).FirstOrDefaultAsync();
        if (teamId == null) return ServiceResult<ReviewDto>.Fail("No team worked on this report, so there is no team to rate.");

        var review = new TeamReview
        {
            IncidentId = incidentId,
            EventId = r.EventId,
            TeamId = teamId.Value,
            ReviewerId = caller.UserId,
            Stars = request.Stars!.Value,
            Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.TeamReviews.Add(review);
        await _db.SaveChangesAsync();
        return ServiceResult<ReviewDto>.Ok((await Project(_db.TeamReviews.Where(x => x.ReviewId == review.ReviewId)).FirstAsync()));
    }

    public async Task<ServiceResult<ReviewDto?>> GetForIncidentAsync(Caller caller, int incidentId)
    {
        var r = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (r == null) return ServiceResult<ReviewDto?>.NotFound("Incident not found.");
        var allowed = r.ReporterId == caller.UserId || caller.IsSuperAdmin || (caller.IsAdmin && r.Event!.AdminUserId == caller.UserId);
        if (!allowed) return ServiceResult<ReviewDto?>.Forbidden("You can't view this report.");
        return ServiceResult<ReviewDto?>.Ok(await Project(_db.TeamReviews.Where(x => x.IncidentId == incidentId)).FirstOrDefaultAsync());
    }

    public async Task<ServiceResult<EventReviewsDto>> GetForEventAsync(int eventId)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return ServiceResult<EventReviewsDto>.NotFound("Event not found.");

        var all = _db.TeamReviews.Where(x => x.EventId == eventId);
        var teams = await all.GroupBy(x => new { x.TeamId, x.Team!.TeamName })
            .Select(g => new TeamRatingDto { TeamId = g.Key.TeamId, TeamName = g.Key.TeamName, Count = g.Count(), Average = g.Average(x => x.Stars) })
            .ToListAsync();
        var count = teams.Sum(t => t.Count);

        return ServiceResult<EventReviewsDto>.Ok(new EventReviewsDto
        {
            EventId = eventId,
            EventName = ev.EventName,
            Count = count,
            Average = count == 0 ? 0 : Math.Round(teams.Sum(t => t.Average * t.Count) / count, 1),
            Teams = teams.Select(t => { t.Average = Math.Round(t.Average, 1); return t; }).OrderByDescending(t => t.Average).ToList(),
            Latest = (await Project(all.OrderByDescending(x => x.CreatedAt).Take(20)).ToListAsync())
                .Select(x => { x.ReviewerName = x.ReviewerName.Split(' ')[0]; return x; }).ToList() // first name only, for privacy
        });
    }

    private IQueryable<ReviewDto> Project(IQueryable<TeamReview> q) => q.Select(x => new ReviewDto
    {
        ReviewId = x.ReviewId,
        IncidentId = x.IncidentId,
        ReferenceNumber = x.Incident!.ReferenceNumber,
        TeamId = x.TeamId,
        TeamName = x.Team!.TeamName,
        ReviewerName = _db.Users.Where(u => u.Id == x.ReviewerId).Select(u => u.FullName).FirstOrDefault() ?? "Visitor",
        Stars = x.Stars,
        Comment = x.Comment,
        CreatedAt = x.CreatedAt
    });
}
