using System.ComponentModel.DataAnnotations;
using EventHero.Application.Events;
using EventHero.Application.Users;
using EventHero.Domain.Enums;

namespace EventHero.Web.Models;

// The Super Admin's form for a new event or an edit. Times are the local time people read.
public class EventFormViewModel
{
    public int? EventId { get; set; } // null = a new event

    [Required(ErrorMessage = "Write the event name."), StringLength(100, MinimumLength = 3)]
    public string EventName { get; set; } = "";

    public EventType Type { get; set; } = EventType.Other;

    [Required(ErrorMessage = "Write where it is."), StringLength(150, MinimumLength = 3)]
    public string Venue { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose when it starts.")]
    public DateTime? StartsAt { get; set; }

    [Required(ErrorMessage = "Choose when it ends.")]
    public DateTime? EndsAt { get; set; }

    [Required(ErrorMessage = "Tap the map on the middle of the event.")]
    public double? CenterLatitude { get; set; }

    [Required(ErrorMessage = "Tap the map on the middle of the event.")]
    public double? CenterLongitude { get; set; }

    [Required, Range(50, 20000, ErrorMessage = "The area must be 50 m to 20 km.")]
    public int? RadiusMeters { get; set; } = 500;

    public bool IsActive { get; set; } = true;

    // Shown on the edit page only
    public IList<ZoneDto> Zones { get; set; } = [];
    public IList<UserDto> Admins { get; set; } = [];
    public int? AdminUserId { get; set; }
    public string? AdminName { get; set; }
}

// A new zone of an event (a tap on the map)
public class ZoneFormModel
{
    [Required(ErrorMessage = "Write the zone name."), StringLength(50, MinimumLength = 2)]
    public string ZoneName { get; set; } = "";

    [StringLength(250)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Tap the map where the zone is.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Tap the map where the zone is.")]
    public double? Longitude { get; set; }
}
