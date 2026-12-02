using System.ComponentModel.DataAnnotations;
using EventHero.Domain.Enums;

namespace EventHero.Application.Events;

// ---------- Events ----------

public class SaveEventRequest
{
    [Required, StringLength(100, MinimumLength = 3)]
    public string EventName { get; set; } = "";

    // Match, Concert, Festival, Expo, Marathon or Other
    public EventType Type { get; set; } = EventType.Other;

    [Required, StringLength(150, MinimumLength = 3)]
    public string Venue { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    public DateTime? StartsAt { get; set; }

    [Required]
    public DateTime? EndsAt { get; set; }

    [Required, Range(-90, 90)]
    public double? CenterLatitude { get; set; }

    [Required, Range(-180, 180)]
    public double? CenterLongitude { get; set; }

    // The event area is a circle: 50 m up to 20 km
    [Required, Range(50, 20000)]
    public int? RadiusMeters { get; set; }

    public bool IsActive { get; set; } = true;
}

// The Super Admin chooses who runs the event
public class AssignEventAdminRequest
{
    [Required, Range(1, int.MaxValue)]
    public int? AdminUserId { get; set; }
}

public class EventDto
{
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public EventType Type { get; set; }
    public string Venue { get; set; } = "";
    public string? Description { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public double CenterLatitude { get; set; }
    public double CenterLongitude { get; set; }
    public int RadiusMeters { get; set; }
    public int? AdminUserId { get; set; }
    public string? AdminName { get; set; }
    public bool IsActive { get; set; }
    public bool IsRunningNow { get; set; }
    public int ZoneCount { get; set; }
}

// ---------- Zones ----------

public class SaveZoneRequest
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string ZoneName { get; set; } = "";

    [StringLength(250)]
    public string? Description { get; set; }

    [Required, Range(-90, 90)]
    public double? Latitude { get; set; }

    [Required, Range(-180, 180)]
    public double? Longitude { get; set; }

    public bool IsActive { get; set; } = true;
}

public class ZoneDto
{
    public int ZoneId { get; set; }
    public int EventId { get; set; }
    public string ZoneName { get; set; } = "";
    public string? Description { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsActive { get; set; }
}
