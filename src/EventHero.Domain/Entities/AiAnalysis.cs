using EventHero.Domain.Enums;

namespace EventHero.Domain.Entities;

// The 3 kinds of questions we ask the AI about a report
public static class AiKinds
{
    public const string Classify = "Classify";   // Day 9: which category?
    public const string Priority = "Priority";   // Day 10: how urgent?
    public const string Summary = "Summary";     // Day 10: one short line
}

// One answer from the AI about a report (the "AIAnalyses" table).
// A report can be analyzed again (for example after it is edited), so it can have many rows.
public class AiAnalysis
{
    public int AnalysisId { get; set; }

    public int IncidentId { get; set; }

    // What we asked: Classify, Priority or Summary (see AiKinds)
    public string Kind { get; set; } = AiKinds.Classify;

    // The AI's answer (only the field of this Kind is filled)
    public int? SuggestedCategoryId { get; set; }           // Classify
    public IncidentPriority? SuggestedPriority { get; set; } // Priority
    public string? Summary { get; set; }                     // Summary

    public double Confidence { get; set; }      // 0.0 - 1.0, how sure the AI is
    public string? Reason { get; set; }         // one short sentence from the AI

    public string Model { get; set; } = "";     // which AI model answered, e.g. gemini-3.5-flash

    // The Admin's decision: null = not decided yet, true = accepted, false = ignored
    public bool? Accepted { get; set; }
    public int? DecidedById { get; set; }
    public DateTime? DecidedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Incident? Incident { get; set; }
    public Category? SuggestedCategory { get; set; }
}
