namespace EventHero.Domain.Entities;

// A place inside an event: Gate 1, North Stand, Food Court, Parking A...
// Each event has its own zones.
public class Zone
{
    public int ZoneId { get; set; }
    public int EventId { get; set; }
    public string ZoneName { get; set; } = "";
    public string? Description { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsActive { get; set; } = true;

    public Event? Event { get; set; }
}
