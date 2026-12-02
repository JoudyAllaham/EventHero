using EventHero.Application.Common;
using EventHero.Application.Trust;
using EventHero.Domain.Constants;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Trust;

// Day 19: how much can we trust a report? Several signs together, never one alone.
// Start at 20 points, each sign adds or removes points, then 0-100 -> High / Medium / Low.
public class TrustService : ITrustService
{
    private readonly EventHeroDbContext _db;

    public TrustService(EventHeroDbContext db) => _db = db;

    // Reports of the same type this close (meters) and this near in time (minutes) count as "the same thing"
    private const double NearMeters = 150;
    private const int NearMinutes = 20;

    public async Task<ServiceResult<TrustDto>> GetAsync(Caller caller, int incidentId)
    {
        var r = await _db.Incidents.Include(i => i.Event).Include(i => i.Category).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (r == null) return ServiceResult<TrustDto>.NotFound("Incident not found.");
        if (!caller.IsSuperAdmin && !(caller.IsAdmin && r.Event!.AdminUserId == caller.UserId))
            return ServiceResult<TrustDto>.Forbidden("Only the Admin of this event can see this.");

        var signals = new List<TrustSignalDto>();
        var score = 20;
        void Add(int points, string text) { score += points; signals.Add(new TrustSignalDto { Text = text, Good = points > 0 }); }

        // 1) A team member went and looked: the strongest sign of all
        var checks = await _db.Assignments.Where(a => a.IncidentId == incidentId && a.Kind == AssignmentKind.Check && a.CheckIsReal != null)
            .Select(a => new { a.CheckIsReal, a.Team!.TeamName }).ToListAsync();
        var fake = checks.FirstOrDefault(c => c.CheckIsReal == false);
        if (fake != null)
            return ServiceResult<TrustDto>.Ok(new TrustDto
            {
                IncidentId = incidentId, Score = 0, Level = "Fake",
                Signals = [new TrustSignalDto { Text = $"{fake.TeamName} went and found nothing", Good = false }]
            });
        var real = checks.FirstOrDefault(c => c.CheckIsReal == true);
        if (real != null) Add(45, $"Confirmed real by {real.TeamName}");

        // 2) Other people reported the same thing, close by and at the same time
        var from = r.CreatedAt.AddMinutes(-NearMinutes);
        var to = r.CreatedAt.AddMinutes(NearMinutes);
        var others = await _db.Incidents
            .Where(i => i.EventId == r.EventId && i.IncidentId != r.IncidentId && i.CategoryId == r.CategoryId
                     && i.CreatedAt >= from && i.CreatedAt <= to)
            .Select(i => new { i.Latitude, i.Longitude, i.ReporterId, i.DuplicateOfIncidentId })
            .ToListAsync();
        var same = others.Count(o => o.ReporterId != r.ReporterId
                                  && (o.DuplicateOfIncidentId == r.IncidentId
                                      || Geo.DistanceMeters(r.Latitude, r.Longitude, o.Latitude, o.Longitude) <= NearMeters));
        if (same >= 2) Add(30, $"{same} more people reported the same thing nearby");
        else if (same == 1) Add(20, "1 more person reported the same thing nearby");
        else signals.Add(new TrustSignalDto { Text = "Only this visitor reported it so far", Good = false });

        // 3) Sent from inside the event area (the website refuses reports from outside)
        Add(10, "Sent from inside the event area");

        // 4) The photo: live from the camera is better than one picked from the gallery
        var photos = await _db.IncidentImages.Where(i => i.IncidentId == incidentId && i.ImageType == ImageType.Before)
            .Select(i => i.IsLivePhoto).ToListAsync();
        var rule = PhotoRules.For(r.Category!.CategoryName);
        if (photos.Any(live => live)) Add(25, "Live photo taken in the app");
        else if (photos.Count > 0) Add(5, "Photo picked from the gallery (it could be old or edited)");
        else if (rule == PhotoRule.Required) Add(-10, "No photo, and this type needs one");

        // 5) The sender's history (strikes follow the visitor to every event)
        var user = await _db.Users.Where(u => u.Id == r.ReporterId).Select(u => new { u.StrikeCount }).FirstOrDefaultAsync();
        var solved = await _db.Incidents.CountAsync(i => i.ReporterId == r.ReporterId && i.IncidentId != r.IncidentId
                                                       && (i.Status == IncidentStatus.Resolved || i.Status == IncidentStatus.Closed));
        if (user?.StrikeCount > 0) Add(-20 * user.StrikeCount, $"{user.StrikeCount} fake report{(user.StrikeCount > 1 ? "s" : "")} before");
        else if (solved > 0) Add(15, $"{solved} earlier report{(solved > 1 ? "s were" : " was")} real and solved");
        else Add(5, "New visitor, no fake reports");

        score = Math.Clamp(score, 0, 100);
        return ServiceResult<TrustDto>.Ok(new TrustDto
        {
            IncidentId = incidentId,
            Score = score,
            Level = score >= 70 ? "High" : score >= 40 ? "Medium" : "Low",
            Signals = signals.OrderByDescending(s => s.Good).ToList()
        });
    }
}
