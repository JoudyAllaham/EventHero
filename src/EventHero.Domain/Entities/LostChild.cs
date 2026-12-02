namespace EventHero.Domain.Entities;

// Extra details of a "lost child" report (the "LostChildren" table).
// The report itself is a normal Incident (category "Lost Person", always Critical); this table adds the child's details.
public class LostChild
{
    // Same id as the report (one-to-one)
    public int IncidentId { get; set; }

    public string ChildName { get; set; } = "";
    public int Age { get; set; }
    public string Clothes { get; set; } = "";       // e.g. "red T-shirt, blue jeans, white cap"
    public int? LastSeenZoneId { get; set; }

    // The child's photo (an IncidentImage of this report), shown in the alert
    public int? PhotoImageId { get; set; }

    // When a team or the Admin finds the child
    public bool IsFound { get; set; }
    public DateTime? FoundAt { get; set; }
    public int? FoundById { get; set; }

    public Incident? Incident { get; set; }
    public Zone? LastSeenZone { get; set; }
}
