using EventHero.Domain.Enums;

namespace EventHero.Domain.Entities;

// One event: a match, a concert, an expo, a marathon...
// The Super Admin creates it and chooses its Admin.
public class Event
{
    public int EventId { get; set; }
    public string EventName { get; set; } = "";

    // What kind of event it is (EventHero works for every kind, not only matches)
    public EventType Type { get; set; } = EventType.Other;

    public string Venue { get; set; } = "";
    public string? Description { get; set; }

    // Reports are allowed only between these two times
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    // The event area: a circle around the center point.
    // A report outside this circle is rejected.
    public double CenterLatitude { get; set; }
    public double CenterLongitude { get; set; }
    public int RadiusMeters { get; set; }

    // The Admin (control room) of this event
    public int? AdminUserId { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Zone> Zones { get; set; } = new List<Zone>();
}
