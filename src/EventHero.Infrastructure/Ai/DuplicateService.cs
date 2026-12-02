using EventHero.Application.Ai;
using EventHero.Application.Common;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Ai;

// Day 14: twenty people reporting the same spill must not send twenty teams.
public class DuplicateService : IDuplicateService
{
    private const int WindowMinutes = 30;     // reports from the last 30 minutes
    private const double MaxMeters = 100;     // within 100 m
    private const double LikelyFrom = 0.6;    // similarity from 0.6 = "Possible duplicate"

    private readonly EventHeroDbContext _db;
    private readonly IAiClient _ai;

    public DuplicateService(EventHeroDbContext db, IAiClient ai)
    {
        _db = db;
        _ai = ai;
    }

    public async Task<ServiceResult<DuplicateCheckDto>> FindAsync(Caller caller, int incidentId)
    {
        var report = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (report == null) return ServiceResult<DuplicateCheckDto>.NotFound("Incident not found.");
        if (!CanManage(caller, report)) return ServiceResult<DuplicateCheckDto>.Forbidden("Only the Admin of this event can check duplicates.");

        // Step 1 (LINQ + distance): same event, same category, close in time and place
        var near = await NearbyAsync(report);

        // Step 2: how similar is the text? The AI first; if it is down, a simple word match.
        var method = "AI";
        var scores = near.Count == 0 ? [] :
            await _ai.CompareAsync(report.Title, report.Description, near.Select(n => new CompareItem(n.Incident.IncidentId, n.Incident.Title, n.Incident.Description)).ToList());
        if (scores == null)
        {
            method = "Text match";
            scores = near.Select(n => new AiSimilarity(n.Incident.IncidentId, WordMatch(report, n.Incident), "Similar words (AI unavailable)")).ToList();
        }

        var candidates = near.Select(n =>
        {
            var s = scores.FirstOrDefault(x => x.Id == n.Incident.IncidentId);
            var sim = Math.Round(s?.Similarity ?? 0, 2);
            return new DuplicateCandidateDto
            {
                IncidentId = n.Incident.IncidentId,
                ReferenceNumber = n.Incident.ReferenceNumber,
                Title = n.Incident.Title,
                Status = n.Incident.Status,
                DistanceMeters = Math.Round(n.Meters),
                MinutesApart = (int)Math.Abs((n.Incident.CreatedAt - report.CreatedAt).TotalMinutes),
                Similarity = sim,
                IsLikelyDuplicate = sim >= LikelyFrom,
                Reason = s?.Reason
            };
        })
        .OrderByDescending(c => c.Similarity).ThenBy(c => c.DistanceMeters)
        .ToList();

        return ServiceResult<DuplicateCheckDto>.Ok(new DuplicateCheckDto
        {
            IncidentId = report.IncidentId,
            ReferenceNumber = report.ReferenceNumber,
            Method = method,
            Candidates = candidates
        });
    }

    public async Task<ServiceResult<DuplicateCheckDto>> MergeAsync(Caller caller, int incidentId, int intoIncidentId)
    {
        if (incidentId == intoIncidentId) return ServiceResult<DuplicateCheckDto>.Fail("A report can't be a duplicate of itself.");

        var report = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (report == null) return ServiceResult<DuplicateCheckDto>.NotFound("Incident not found.");
        if (!CanManage(caller, report)) return ServiceResult<DuplicateCheckDto>.Forbidden("Only the Admin of this event can merge reports.");

        var main = await _db.Incidents.FirstOrDefaultAsync(i => i.IncidentId == intoIncidentId);
        if (main == null || main.EventId != report.EventId) return ServiceResult<DuplicateCheckDto>.NotFound("The main report was not found in this event.");
        if (main.DuplicateOfIncidentId != null) return ServiceResult<DuplicateCheckDto>.Fail("The main report is itself a duplicate. Choose the original one.");
        if (report.Status is not (IncidentStatus.New or IncidentStatus.Approved))
            return ServiceResult<DuplicateCheckDto>.Fail($"This report is {report.Status}. Only a report that no team is working on can be merged.");

        // The duplicate is closed (Rejected) and points to the main report. Nothing is deleted.
        var now = DateTime.UtcNow;
        var old = report.Status;
        report.Status = IncidentStatus.Rejected;
        report.DuplicateOfIncidentId = main.IncidentId;
        report.UpdatedAt = now;

        _db.ReportUpdates.Add(new ReportUpdate
        {
            IncidentId = report.IncidentId,
            UserId = caller.UserId,
            OldStatus = old.ToString(),
            NewStatus = IncidentStatus.Rejected.ToString(),
            Note = $"Duplicate of {main.ReferenceNumber}",
            CreatedAt = now
        });
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = caller.UserId,
            Action = "ReportMerged",
            EntityName = "Incident",
            EntityId = report.IncidentId,
            Details = $"{report.ReferenceNumber} -> {main.ReferenceNumber}",
            CreatedAt = now
        });
        await _db.SaveChangesAsync();

        return ServiceResult<DuplicateCheckDto>.Ok(new DuplicateCheckDto
        {
            IncidentId = report.IncidentId,
            ReferenceNumber = report.ReferenceNumber,
            Method = "Merged",
            Candidates = []
        });
    }

    public async Task<string?> QuickFindAsync(int incidentId)
    {
        var report = await _db.Incidents.FindAsync(incidentId);
        if (report == null) return null;
        var near = await NearbyAsync(report);
        var best = near.Select(n => (n.Incident, Score: WordMatch(report, n.Incident)))
                       .Where(x => x.Score >= 0.3)
                       .OrderByDescending(x => x.Score).FirstOrDefault();
        return best.Incident?.ReferenceNumber;
    }

    // ---------- helpers ----------

    // Same event + same category + within 30 minutes (before or after) + within 100 m, not closed as a duplicate
    private async Task<List<(Incident Incident, double Meters)>> NearbyAsync(Incident report)
    {
        var from = report.CreatedAt.AddMinutes(-WindowMinutes);
        var to = report.CreatedAt.AddMinutes(WindowMinutes);

        var sameTime = await _db.Incidents
            .Where(i => i.IncidentId != report.IncidentId
                     && i.EventId == report.EventId
                     && i.CategoryId == report.CategoryId
                     && i.CreatedAt >= from && i.CreatedAt <= to
                     && i.Status != IncidentStatus.Rejected
                     && i.DuplicateOfIncidentId == null)
            .ToListAsync();

        // Distance (Haversine) in C#: SQL can't do it easily
        return sameTime
            .Select(i => (Incident: i, Meters: Geo.DistanceMeters(report.Latitude, report.Longitude, i.Latitude, i.Longitude)))
            .Where(x => x.Meters <= MaxMeters)
            .OrderBy(x => x.Meters)
            .Take(10)
            .ToList();
    }

    // The fallback when the AI is down: how many words the two reports share (0..1)
    private static double WordMatch(Incident a, Incident b)
    {
        static HashSet<string> Words(Incident i) =>
            (i.Title + " " + i.Description).ToLowerInvariant()
                .Split([' ', ',', '.', '!', '?', ';', ':', '-', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 3)
                .ToHashSet();

        var wa = Words(a);
        var wb = Words(b);
        if (wa.Count == 0 || wb.Count == 0) return 0;
        return (double)wa.Intersect(wb).Count() / wa.Union(wb).Count();
    }

    private static bool CanManage(Caller caller, Incident incident) =>
        caller.IsSuperAdmin || (caller.IsAdmin && incident.Event!.AdminUserId == caller.UserId);
}
