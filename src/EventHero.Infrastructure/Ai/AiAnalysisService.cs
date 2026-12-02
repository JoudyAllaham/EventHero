using EventHero.Application.Ai;
using EventHero.Application.Common;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventHero.Infrastructure.Ai;

public class AiAnalysisService : IAiAnalysisService
{
    private readonly EventHeroDbContext _db;
    private readonly IAiClient _ai;
    private readonly ILogger<AiAnalysisService> _logger;

    public AiAnalysisService(EventHeroDbContext db, IAiClient ai, ILogger<AiAnalysisService> logger)
    {
        _db = db;
        _ai = ai;
        _logger = logger;
    }

    // ---------- Day 9: classify ----------

    public async Task<ServiceResult<AiAnalysisDto>> ClassifyAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<AiAnalysisDto>.NotFound("Incident not found.");
        if (!CanManage(caller, incident)) return ServiceResult<AiAnalysisDto>.Forbidden("Only the Admin of this event can use AI on its reports.");
        if (!_ai.IsConfigured) return ServiceResult<AiAnalysisDto>.Fail("The AI is not set up yet (no API key).");

        var analysis = await RunClassifyAsync(incident);
        if (analysis == null) return ServiceResult<AiAnalysisDto>.Fail("The AI could not answer now. Please try again.");

        return ServiceResult<AiAnalysisDto>.Ok((await GetDtoAsync(analysis.AnalysisId))!);
    }

    // Called right after a visitor sends a report: the AI suggests the category AND the priority.
    // The Admin then finds both suggestions ready and decides.
    public async Task TryAnalyzeNewReportAsync(int incidentId)
    {
        if (!_ai.IsConfigured) return;
        try
        {
            var incident = await _db.Incidents.FindAsync(incidentId);
            if (incident == null) return;
            var type = await RunClassifyAsync(incident);
            var priority = await RunPrioritizeAsync(incident);

            // Day 19: the AI step shows on the timeline too ("AI helper read it: Medical, High")
            if (type != null || priority != null)
            {
                var typeName = type?.SuggestedCategoryId is int cid
                    ? await _db.Categories.Where(c => c.CategoryId == cid).Select(c => c.CategoryName).FirstOrDefaultAsync()
                    : null;
                var parts = new[] { typeName, priority?.SuggestedPriority?.ToString() }.Where(x => x != null);
                _db.ReportUpdates.Add(new ReportUpdate
                {
                    IncidentId = incident.IncidentId,
                    UserId = incident.ReporterId,
                    OldStatus = incident.Status.ToString(),
                    NewStatus = "AiChecked",
                    Note = "AI helper read it and suggests: " + string.Join(", ", parts) + ". The control room decides.",
                    CreatedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            // The report is already saved. A failed AI call must never cancel it.
            _logger.LogWarning(ex, "Auto AI analysis failed for incident {Id}", incidentId);
        }
    }

    // ---------- Day 10: priority ----------

    public async Task<ServiceResult<AiAnalysisDto>> PrioritizeAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<AiAnalysisDto>.NotFound("Incident not found.");
        if (!CanManage(caller, incident)) return ServiceResult<AiAnalysisDto>.Forbidden("Only the Admin of this event can use AI on its reports.");
        if (!_ai.IsConfigured) return ServiceResult<AiAnalysisDto>.Fail("The AI is not set up yet (no API key).");

        var analysis = await RunPrioritizeAsync(incident);
        if (analysis == null) return ServiceResult<AiAnalysisDto>.Fail("The AI could not answer now. Please try again.");

        return ServiceResult<AiAnalysisDto>.Ok((await GetDtoAsync(analysis.AnalysisId))!);
    }

    // ---------- Day 10: summary ----------

    public async Task<ServiceResult<SummaryDto>> SummarizeAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<SummaryDto>.NotFound("Incident not found.");
        if (!CanManage(caller, incident) && !await IsAssignedTeamMemberAsync(caller, incidentId))
            return ServiceResult<SummaryDto>.Forbidden("Only the Admin of this event or the team working on this report can see its summary.");

        AiSummary? answer = null;
        try
        {
            answer = await _ai.SummarizeAsync(incident.Title, incident.Description);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI summary failed for incident {Id}", incidentId);
        }

        // Fallback: the AI is off or down, so the team still gets something to read
        if (answer == null)
        {
            return ServiceResult<SummaryDto>.Ok(new SummaryDto
            {
                IncidentId = incidentId,
                Summary = Fallback(incident.Description),
                FromAi = false
            });
        }

        var summary = Cut(answer.Summary, 200)!;
        _db.AiAnalyses.Add(new AiAnalysis
        {
            IncidentId = incidentId,
            Kind = AiKinds.Summary,
            Summary = summary,
            Model = answer.Model,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        return ServiceResult<SummaryDto>.Ok(new SummaryDto
        {
            IncidentId = incidentId,
            Summary = summary,
            FromAi = true,
            Model = answer.Model
        });
    }

    // ---------- list and decision ----------

    public async Task<ServiceResult<IList<AiAnalysisDto>>> GetForIncidentAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<IList<AiAnalysisDto>>.NotFound("Incident not found.");
        if (!CanManage(caller, incident)) return ServiceResult<IList<AiAnalysisDto>>.Forbidden("Only the Admin of this event can see the AI results.");

        var list = await Project(_db.AiAnalyses.Where(a => a.IncidentId == incidentId).OrderByDescending(a => a.CreatedAt)).ToListAsync();
        return ServiceResult<IList<AiAnalysisDto>>.Ok(list);
    }

    public async Task<ServiceResult<AiAnalysisDto>> DecideAsync(Caller caller, int analysisId, bool accept, IncidentPriority? overridePriority)
    {
        var analysis = await _db.AiAnalyses.Include(a => a.Incident!).ThenInclude(i => i.Event)
                                           .FirstOrDefaultAsync(a => a.AnalysisId == analysisId);
        if (analysis == null) return ServiceResult<AiAnalysisDto>.NotFound("AI result not found.");
        if (!CanManage(caller, analysis.Incident!)) return ServiceResult<AiAnalysisDto>.Forbidden("Only the Admin of this event can decide.");
        if (analysis.Kind == AiKinds.Summary) return ServiceResult<AiAnalysisDto>.Fail("A summary does not need a decision.");
        if (analysis.Accepted != null) return ServiceResult<AiAnalysisDto>.Fail("This AI result was already decided.");
        if (overridePriority.HasValue && (analysis.Kind != AiKinds.Priority || accept))
            return ServiceResult<AiAnalysisDto>.Fail("Give your own priority only when you do not accept an AI priority.");
        if (overridePriority.HasValue && !Enum.IsDefined(overridePriority.Value))
            return ServiceResult<AiAnalysisDto>.Fail("Unknown priority.");

        var incident = analysis.Incident!;
        var changed = false;

        if (analysis.Kind == AiKinds.Classify && accept && analysis.SuggestedCategoryId.HasValue)
        {
            incident.CategoryId = analysis.SuggestedCategoryId.Value;   // Accept = the AI's category
            changed = true;
        }
        else if (analysis.Kind == AiKinds.Priority && accept && analysis.SuggestedPriority.HasValue)
        {
            incident.Priority = analysis.SuggestedPriority.Value;       // Accept = the AI's priority
            changed = true;
        }
        else if (analysis.Kind == AiKinds.Priority && overridePriority.HasValue)
        {
            incident.Priority = overridePriority.Value;                 // Override = the Admin's own priority
            changed = true;
        }

        if (changed) incident.UpdatedAt = DateTime.UtcNow;
        analysis.Accepted = accept;
        analysis.DecidedById = caller.UserId;
        analysis.DecidedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ServiceResult<AiAnalysisDto>.Ok((await GetDtoAsync(analysisId))!);
    }

    // ---------- helpers ----------

    // Ask the AI for a category, CHECK the answer, and save it in AIAnalyses
    private async Task<AiAnalysis?> RunClassifyAsync(Incident incident)
    {
        var categories = await _db.Categories.Where(c => c.IsActive).ToListAsync();
        var answer = await _ai.ClassifyAsync(incident.Title, incident.Description, categories.Select(c => c.CategoryName).ToList());
        if (answer == null) return null;

        // Check: the answer must be one of OUR categories, otherwise we don't trust it
        var match = categories.FirstOrDefault(c => string.Equals(c.CategoryName, answer.CategoryName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match == null)
        {
            _logger.LogWarning("AI answered an unknown category: {Name}", answer.CategoryName);
            return null;
        }

        var analysis = new AiAnalysis
        {
            IncidentId = incident.IncidentId,
            Kind = AiKinds.Classify,
            SuggestedCategoryId = match.CategoryId,
            Confidence = answer.Confidence,
            Reason = Cut(answer.Reason, 300),
            Model = answer.Model,
            CreatedAt = DateTime.UtcNow
        };
        _db.AiAnalyses.Add(analysis);
        await _db.SaveChangesAsync();
        return analysis;
    }

    // Ask the AI for a priority, CHECK the answer, and save it in AIAnalyses
    private async Task<AiAnalysis?> RunPrioritizeAsync(Incident incident)
    {
        var answer = await _ai.PrioritizeAsync(incident.Title, incident.Description);
        if (answer == null) return null;

        // Check: the answer must be one of OUR 4 priorities, otherwise we don't trust it
        if (!Enum.TryParse<IncidentPriority>(answer.Priority.Trim(), true, out var priority) || !Enum.IsDefined(priority))
        {
            _logger.LogWarning("AI answered an unknown priority: {Value}", answer.Priority);
            return null;
        }

        var analysis = new AiAnalysis
        {
            IncidentId = incident.IncidentId,
            Kind = AiKinds.Priority,
            SuggestedPriority = priority,
            Confidence = answer.Confidence,
            Reason = Cut(answer.Reason, 300),
            Model = answer.Model,
            CreatedAt = DateTime.UtcNow
        };
        _db.AiAnalyses.Add(analysis);
        await _db.SaveChangesAsync();
        return analysis;
    }

    // The fallback summary: the first 100 characters + "AI unavailable"
    private static string Fallback(string description)
    {
        var text = description.Trim();
        if (text.Length > 100) text = text[..100] + "...";
        return text + " (AI unavailable)";
    }

    private static string? Cut(string? s, int max) => s?.Length > max ? s[..max] : s;

    private static bool CanManage(Caller caller, Incident incident) =>
        caller.IsSuperAdmin || (caller.IsAdmin && incident.Event!.AdminUserId == caller.UserId);

    // A Field Team member can read the summary only if their team got this report (and the task was not cancelled)
    private Task<bool> IsAssignedTeamMemberAsync(Caller caller, int incidentId) =>
        caller.IsFieldTeam
            ? _db.Assignments.AnyAsync(a => a.IncidentId == incidentId
                                         && a.Status != AssignmentStatus.Cancelled
                                         && _db.TeamMembers.Any(m => m.TeamId == a.TeamId && m.UserId == caller.UserId))
            : Task.FromResult(false);

    private Task<AiAnalysisDto?> GetDtoAsync(int id) =>
        Project(_db.AiAnalyses.Where(a => a.AnalysisId == id)).FirstOrDefaultAsync();

    private static IQueryable<AiAnalysisDto> Project(IQueryable<AiAnalysis> query) =>
        query.Select(a => new AiAnalysisDto
        {
            AnalysisId = a.AnalysisId,
            IncidentId = a.IncidentId,
            Kind = a.Kind,
            CurrentCategoryId = a.Incident!.CategoryId,
            CurrentCategoryName = a.Incident.Category!.CategoryName,
            SuggestedCategoryId = a.SuggestedCategoryId,
            SuggestedCategoryName = a.SuggestedCategory != null ? a.SuggestedCategory.CategoryName : null,
            SameAsVisitor = a.SuggestedCategoryId == a.Incident.CategoryId,
            CurrentPriority = a.Incident.Priority,
            SuggestedPriority = a.SuggestedPriority,
            Summary = a.Summary,
            Confidence = a.Confidence,
            Reason = a.Reason,
            Model = a.Model,
            Accepted = a.Accepted,
            CreatedAt = a.CreatedAt
        });
}
