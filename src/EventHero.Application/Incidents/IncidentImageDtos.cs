using EventHero.Application.Common;
using EventHero.Domain.Enums;

namespace EventHero.Application.Incidents;

// Upload rules in one place
public static class ImageRules
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB
    public const int MaxImagesPerIncident = 5;
    public static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png"];
}

// The folder where photos are saved. It is outside wwwroot, so nobody can open a photo
// without logging in: photos are sent only through the API, after checking who is asking.
public record UploadSettings(string RootFolder);

// What the API sends back for one photo
public class IncidentImageDto
{
    public int ImageId { get; set; }
    public int IncidentId { get; set; }
    public ImageType ImageType { get; set; }
    public bool IsLivePhoto { get; set; } // Day 19: taken with the camera in the website
    public string Url { get; set; } = ""; // where to download the photo
    public DateTime UploadedAt { get; set; }
}

// The photo file itself, ready to send back
public record ImageFile(string FullPath, string ContentType);

public interface IIncidentImageService
{
    // fileName and size come from the uploaded file; content is the file's bytes
    Task<ServiceResult<IncidentImageDto>> UploadAsync(Caller caller, int incidentId, string fileName, long size, Stream content, bool isLivePhoto = false);
    Task<ServiceResult<IList<IncidentImageDto>>> GetAllAsync(Caller caller, int incidentId);
    Task<ServiceResult<ImageFile>> GetFileAsync(Caller caller, int incidentId, int imageId);
}
