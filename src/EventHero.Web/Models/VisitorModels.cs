using System.ComponentModel.DataAnnotations;
using EventHero.Domain.Enums;
using EventHero.Application.Assignments;
using EventHero.Application.Categories;
using EventHero.Application.Events;
using EventHero.Application.Incidents;
using EventHero.Application.Notifications;
using Microsoft.AspNetCore.Http;

namespace EventHero.Web.Models;

// "My reports" page
public class VisitorHomeViewModel
{
    public IList<IncidentDto> Reports { get; set; } = [];
    public IList<NotificationDto> Notifications { get; set; } = [];
}

// One report: its journey, updates and photos
public class ReportDetailsViewModel
{
    public IncidentDto Report { get; set; } = new();
    public IList<ReportUpdateDto> Updates { get; set; } = [];
    public IList<IncidentImageDto> Photos { get; set; } = [];
    public EventHero.Application.Reviews.ReviewDto? Review { get; set; } // Day 19: the visitor's stars for the team
}

// Day 19: an event's reviews, for visitors
public class EventReviewsViewModel
{
    public EventHero.Application.Reviews.EventReviewsDto Reviews { get; set; } = new();
}

// The report form (phone first: few fields, the map does the rest)
public class ReportFormViewModel
{
    [Required(ErrorMessage = "Choose the event.")]
    public int? EventId { get; set; }

    // 0 = "Not sure": the AI suggests the type after sending
    [Required(ErrorMessage = "Choose the type.")]
    public int? CategoryId { get; set; }

    public int? ZoneId { get; set; }

    [Required(ErrorMessage = "Write a short title."), StringLength(100, MinimumLength = 5, ErrorMessage = "The title needs 5 to 100 characters.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Tell us what happened."), StringLength(1000, MinimumLength = 10, ErrorMessage = "Write at least 10 characters.")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Tap the map to choose the spot.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Tap the map to choose the spot.")]
    public double? Longitude { get; set; }

    [StringLength(200)]
    public string? LocationDetails { get; set; }

    public IFormFile? Photo { get; set; }

    // Day 19: true = taken with the camera inside the website (live), false = chosen from the device
    public bool PhotoIsLive { get; set; }

    // Lists for the form
    public IList<EventDto> Events { get; set; } = [];
    public IList<CategoryDto> Categories { get; set; } = [];
}

// The Lost Child form
public class LostChildFormViewModel
{
    [Required(ErrorMessage = "Choose the event.")]
    public int? EventId { get; set; }

    [Required(ErrorMessage = "Write the child's name."), StringLength(60, MinimumLength = 2)]
    public string ChildName { get; set; } = "";

    [Required(ErrorMessage = "Write the age."), Range(0, 17, ErrorMessage = "Age must be 0 to 17.")]
    public int? Age { get; set; }

    [Required(ErrorMessage = "Describe the clothes."), StringLength(200, MinimumLength = 3)]
    public string Clothes { get; set; } = "";

    public int? LastSeenZoneId { get; set; }

    [Required(ErrorMessage = "Tap the map where you last saw the child.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Tap the map where you last saw the child.")]
    public double? Longitude { get; set; }

    [StringLength(500)]
    public string? MoreDetails { get; set; }

    [Phone, StringLength(20)]
    public string? ContactPhone { get; set; }

    public IFormFile? Photo { get; set; }

    public IList<EventDto> Events { get; set; } = [];
}

// The report timeline (paper plane + icon bubbles). The same box is shown to the visitor, the admin and the team.
public record TimelineViewModel(IncidentStatus Status, DateTime CreatedAt, IList<ReportUpdateDto> Updates, bool Compact = false);

// Day 19: the chat box of a report. Folded = a small "Chat" button that opens it (on the cards).
public record ChatViewModel(int IncidentId, bool CanWrite, bool Folded = false);
