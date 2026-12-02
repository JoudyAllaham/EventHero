using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;

namespace EventHero.Application.LostChildren;

// The special "lost child" form (sent as multipart/form-data, with an optional photo)
public class CreateLostChildRequest
{
    [Required, Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, StringLength(60, MinimumLength = 2)]
    public string ChildName { get; set; } = "";

    [Required, Range(0, 17)]
    public int? Age { get; set; }

    [Required, StringLength(200, MinimumLength = 3)]
    public string Clothes { get; set; } = "";       // what the child is wearing

    public int? LastSeenZoneId { get; set; }

    // Where the parent is / last saw the child
    [Required, Range(-90, 90)]
    public double? Latitude { get; set; }

    [Required, Range(-180, 180)]
    public double? Longitude { get; set; }

    [StringLength(500)]
    public string? MoreDetails { get; set; }        // e.g. "has a small backpack, speaks Arabic and English"

    [Phone, StringLength(20)]
    public string? ContactPhone { get; set; }
}

public class LostChildDto
{
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string ChildName { get; set; } = "";
    public int Age { get; set; }
    public string Clothes { get; set; } = "";
    public string? LastSeenZoneName { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsFound { get; set; }
    public DateTime? FoundAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // If the report was saved but the photo was not (wrong type, too big...), this says why
    public string? PhotoWarning { get; set; }
}

// The photo as the controller received it
public record LostChildPhoto(string FileName, long Size, Stream Content);

public interface ILostChildService
{
    // Parent: creates a Critical "Lost Person" report + the child's details + the photo
    Task<ServiceResult<LostChildDto>> CreateAsync(int parentId, CreateLostChildRequest request, LostChildPhoto? photo);

    // Admin or any field team member of the event: the child was found (the report becomes Resolved)
    Task<ServiceResult<LostChildDto>> MarkFoundAsync(Caller caller, int incidentId);

    // Admin and field teams: the children still missing (or all, with includeFound)
    Task<ServiceResult<IList<LostChildDto>>> GetForEventAsync(Caller caller, int eventId, bool includeFound);
}
