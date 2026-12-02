using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;
using EventHero.Domain.Enums;

namespace EventHero.Application.Ai;

// One report to compare with (sent to the AI)
public record CompareItem(int Id, string Title, string Description);

// The AI's answer for one candidate: 0 = different problem, 1 = surely the same problem
public record AiSimilarity(int Id, double Similarity, string? Reason);

public class DuplicateCandidateDto
{
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public IncidentStatus Status { get; set; }
    public double DistanceMeters { get; set; }
    public int MinutesApart { get; set; }
    public double Similarity { get; set; }       // 0..1
    public bool IsLikelyDuplicate { get; set; }   // Similarity >= 0.6 -> "Possible duplicate"
    public string? Reason { get; set; }
}

public class DuplicateCheckDto
{
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string Method { get; set; } = "";      // "AI" or "Text match" (when the AI is down)
    public IList<DuplicateCandidateDto> Candidates { get; set; } = [];
}

public class MergeDuplicateRequest
{
    // The main report that stays open (this report is closed as its duplicate)
    [Required, Range(1, int.MaxValue)]
    public int? IntoIncidentId { get; set; }
}

public interface IDuplicateService
{
    // Admin: possible duplicates of one report (same category, last 30 minutes, within 100 m, similar text)
    Task<ServiceResult<DuplicateCheckDto>> FindAsync(Caller caller, int incidentId);

    // Admin decides: this report is the same as another one -> it is closed and linked to the main one
    Task<ServiceResult<DuplicateCheckDto>> MergeAsync(Caller caller, int incidentId, int intoIncidentId);

    // Fast check (no AI) for the Admin's "new report" pop-up: the reference number of a possible duplicate, or null
    Task<string?> QuickFindAsync(int incidentId);
}
