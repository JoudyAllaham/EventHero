using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;
using EventHero.Domain.Enums;

namespace EventHero.Application.Ai;

// ---------- Talking to the AI (Gemini) ----------

// The AI's raw answers, already read from its JSON
public record AiClassification(string CategoryName, double Confidence, string? Reason, string Model);
public record AiPriority(string Priority, double Confidence, string? Reason, string Model);
public record AiSummary(string Summary, string Model);

// The low-level AI client: sends text, gets JSON back. Returns null if the AI is off or fails.
public interface IAiClient
{
    bool IsConfigured { get; }
    Task<AiClassification?> ClassifyAsync(string title, string description, IReadOnlyList<string> categoryNames, CancellationToken ct = default);
    Task<AiPriority?> PrioritizeAsync(string title, string description, CancellationToken ct = default);
    Task<AiSummary?> SummarizeAsync(string title, string description, CancellationToken ct = default);

    // Day 14: how similar is the report to each candidate? (null = AI down)
    Task<IList<AiSimilarity>?> CompareAsync(string title, string description, IReadOnlyList<CompareItem> candidates, CancellationToken ct = default);
}

// ---------- Our API ----------

// Which report to ask the AI about (used by classify, prioritize and summarize)
public class ClassifyRequest
{
    [Required, Range(1, int.MaxValue)]
    public int? IncidentId { get; set; }
}

public class PrioritizeRequest : ClassifyRequest { }
public class SummarizeRequest : ClassifyRequest { }

public class AiAnalysisDto
{
    public int AnalysisId { get; set; }
    public int IncidentId { get; set; }
    public string Kind { get; set; } = "";

    // Classify
    public int CurrentCategoryId { get; set; }
    public string CurrentCategoryName { get; set; } = "";   // what the visitor chose
    public int? SuggestedCategoryId { get; set; }
    public string? SuggestedCategoryName { get; set; }      // what the AI suggests
    public bool SameAsVisitor { get; set; }

    // Priority
    public IncidentPriority CurrentPriority { get; set; }   // the report's priority now
    public IncidentPriority? SuggestedPriority { get; set; } // what the AI suggests

    // Summary
    public string? Summary { get; set; }

    public double Confidence { get; set; }
    public string? Reason { get; set; }
    public string Model { get; set; } = "";
    public bool? Accepted { get; set; }
    public DateTime CreatedAt { get; set; }
}

// The one-line summary. FromAi = false means the AI was down and we used the fallback.
public class SummaryDto
{
    public int IncidentId { get; set; }
    public string Summary { get; set; } = "";
    public bool FromAi { get; set; }
    public string? Model { get; set; }
}

public interface IAiAnalysisService
{
    // Admin asks the AI to classify a report
    Task<ServiceResult<AiAnalysisDto>> ClassifyAsync(Caller caller, int incidentId);

    // Called right after a visitor sends a report: suggests the category AND the priority.
    // Never fails the report: if the AI is down, it just skips.
    Task TryAnalyzeNewReportAsync(int incidentId);

    // Admin asks the AI how urgent a report is (Low / Medium / High / Critical)
    Task<ServiceResult<AiAnalysisDto>> PrioritizeAsync(Caller caller, int incidentId);

    // Admin or the assigned Field Team: one short line. Never fails because of the AI (fallback).
    Task<ServiceResult<SummaryDto>> SummarizeAsync(Caller caller, int incidentId);

    Task<ServiceResult<IList<AiAnalysisDto>>> GetForIncidentAsync(Caller caller, int incidentId);

    // Admin accepts the suggestion (the report changes) or ignores it.
    // For a priority result, the Admin can also give their own priority instead (override).
    Task<ServiceResult<AiAnalysisDto>> DecideAsync(Caller caller, int analysisId, bool accept, IncidentPriority? overridePriority);
}

public class AiDecisionRequest
{
    [Required]
    public bool? Accept { get; set; }

    // Optional, only for priority results: the Admin's own priority when they don't accept the AI's
    public IncidentPriority? Priority { get; set; }
}
