using EventHero.Application.Common;
using EventHero.Domain.Enums;

namespace EventHero.Application.Dashboard;

// ---------- Part 1: the event map ----------

// Filters for the map: all optional
public class MapQuery
{
    public IncidentPriority? Priority { get; set; }
    public IncidentStatus? Status { get; set; }
}

// Everything the map page needs: where to center, the zones, and one pin per report
public class MapDto
{
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public double CenterLatitude { get; set; }
    public double CenterLongitude { get; set; }
    public int RadiusMeters { get; set; }
    public IList<MapZoneDto> Zones { get; set; } = [];
    public IList<MapPinDto> Pins { get; set; } = [];
}

public record MapZoneDto(int ZoneId, string ZoneName, double Latitude, double Longitude);

// One report as a pin. The page colors it by category.
public class MapPinDto
{
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public IncidentPriority Priority { get; set; }
    public IncidentStatus Status { get; set; }
    public string? ZoneName { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ---------- Part 2: the crowd heatmap ----------

// One hot point. Weight 0..1: a Critical report counts more than a Low one.
public record HeatPointDto(double Latitude, double Longitude, double Weight);

public class HeatmapDto
{
    public int EventId { get; set; }
    public int Minutes { get; set; }       // the time window, e.g. the last 30 minutes
    public int ReportCount { get; set; }
    public IList<HeatPointDto> Points { get; set; } = [];
}

public interface IMapService
{
    Task<ServiceResult<MapDto>> GetMapAsync(Caller caller, int eventId, MapQuery query);
    Task<ServiceResult<HeatmapDto>> GetHeatmapAsync(Caller caller, int eventId, int minutes);
}
