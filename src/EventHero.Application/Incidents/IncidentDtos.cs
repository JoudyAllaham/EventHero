using System.ComponentModel.DataAnnotations;
using EventHero.Domain.Enums;

namespace EventHero.Application.Incidents;

// What the visitor sends to create a report
public class CreateIncidentRequest
{
    [Required, Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, StringLength(100, MinimumLength = 5)]
    public string Title { get; set; } = "";

    [Required, StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = "";

    [Required, Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    public int? ZoneId { get; set; }

    [Required, Range(-90, 90)]
    public double? Latitude { get; set; }

    [Required, Range(-180, 180)]
    public double? Longitude { get; set; }

    [StringLength(200)]
    public string? LocationDetails { get; set; }

    [Phone, StringLength(20)]
    public string? ContactPhone { get; set; }

    // SOS button: the visitor held the button for 3 seconds and could not type. Always Critical.
    public bool IsSos { get; set; }
}

// The visitor can edit the report only while it is still "New"
public class UpdateIncidentRequest
{
    [Required, StringLength(100, MinimumLength = 5)]
    public string Title { get; set; } = "";

    [Required, StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = "";

    [Required, Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    public int? ZoneId { get; set; }

    [Required, Range(-90, 90)]
    public double? Latitude { get; set; }

    [Required, Range(-180, 180)]
    public double? Longitude { get; set; }

    [StringLength(200)]
    public string? LocationDetails { get; set; }

    [Phone, StringLength(20)]
    public string? ContactPhone { get; set; }
}

// The Admin moves the report along: New -> Approved -> Assigned -> InProgress -> Resolved -> Closed
public class UpdateIncidentStatusRequest
{
    [Required]
    public IncidentStatus? Status { get; set; }

    // Day 19: why (shown to the visitor in the timeline), e.g. "Nothing found at Gate 2"
    [StringLength(300)]
    public string? Note { get; set; }

    // Day 19: only with Rejected. true = it was a fake report, so the sender gets a strike (3 strikes = blocked)
    public bool IsFake { get; set; }
}

// The Admin sets the priority by hand (Low / Medium / High / Critical)
public class UpdateIncidentPriorityRequest
{
    [Required]
    public IncidentPriority? Priority { get; set; }
}

// What the API sends back
public class IncidentDto
{
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public int? ZoneId { get; set; }
    public string? ZoneName { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? LocationDetails { get; set; }
    public string? ContactPhone { get; set; }
    public IncidentPriority Priority { get; set; }
    public IncidentStatus Status { get; set; }
    public int ReporterId { get; set; }
    public string? ReporterName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

// Search and filters for the Admin's report list: all are optional.
// Example: /api/incidents?categoryId=2&status=New&zoneId=2&search=child&page=1&pageSize=20
public class IncidentQuery
{
    public int? EventId { get; set; }
    public int? CategoryId { get; set; }
    public int? ZoneId { get; set; }
    public IncidentStatus? Status { get; set; }
    public IncidentPriority? Priority { get; set; }

    // Only reports sent between these two times
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    // A word to look for in the title, description, place or reference number
    [StringLength(100)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
