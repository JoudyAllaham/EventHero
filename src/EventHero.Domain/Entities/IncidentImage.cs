using EventHero.Domain.Enums;

namespace EventHero.Domain.Entities;

// A photo attached to a report ("ReportImages" in the database design).
public class IncidentImage
{
    public int ImageId { get; set; }

    public int IncidentId { get; set; }

    // Where the file is saved, with a new random name, e.g. "incidents/1/3f9c...e1.jpg"
    public string FilePath { get; set; } = "";

    public ImageType ImageType { get; set; } = ImageType.Before;

    // Who uploaded it (the visitor or a field team member)
    public int UploadedById { get; set; }

    // Day 19: true = taken with the camera inside the website (live). false = picked from the gallery (uploaded).
    // A live photo makes the report more trusted.
    public bool IsLivePhoto { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Incident? Incident { get; set; }
}
