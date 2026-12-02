using EventHero.Domain.Enums;

namespace EventHero.Domain.Entities;

// A report sent by a visitor ("incident" is the name used in the project brief).
public class Incident
{
    public int IncidentId { get; set; }

    // Unique number the visitor uses to track the report, e.g. EH-2026-00001
    public string ReferenceNumber { get; set; } = "";

    public string Title { get; set; } = "";
    public string Description { get; set; } = "";

    public int CategoryId { get; set; }
    public int EventId { get; set; }
    public int? ZoneId { get; set; }

    // Exact place of the problem
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? LocationDetails { get; set; } // e.g. "near the stairs, row 12"

    public string? ContactPhone { get; set; }

    public IncidentPriority Priority { get; set; } = IncidentPriority.Medium;
    public IncidentStatus Status { get; set; } = IncidentStatus.New;

    // The visitor who sent it
    public int ReporterId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    // Day 14: if the Admin merged this report into another one (the same problem), the other report's id
    public int? DuplicateOfIncidentId { get; set; }

    public Category? Category { get; set; }
    public Event? Event { get; set; }
    public Zone? Zone { get; set; }

    public List<IncidentImage> Images { get; set; } = [];
}
