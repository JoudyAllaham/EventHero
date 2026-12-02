using EventHero.Application.Incidents;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Photos of a report: the visitor's "before" photo and the field team's "after" photo
[Route("api/incidents/{id:int}/images")]
[Authorize]
public class IncidentImagesController : ApiControllerBase
{
    private readonly IIncidentImageService _images;

    public IncidentImagesController(IIncidentImageService images) => _images = images;

    /// <summary>Visitor (own report) or Field Team: upload one JPG/PNG photo, max 5 MB.</summary>
    [Authorize(Roles = Roles.Visitor + "," + Roles.FieldTeam)]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)] // stop very big uploads early (5 MB photo + form data)
    public async Task<IActionResult> Upload(int id, IFormFile file, [FromForm] bool isLive = false)
    {
        // Day 19: isLive = the photo was taken with the camera inside the website (not picked from the gallery)
        await using var stream = file.OpenReadStream();
        return FromResult(await _images.UploadAsync(CurrentCaller, id, file.FileName, file.Length, stream, isLive),
            dto => Created(dto.Url, dto));
    }

    /// <summary>The list of photos of a report.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(int id) =>
        FromResult(await _images.GetAllAsync(CurrentCaller, id));

    /// <summary>Download one photo (only for people allowed to see the report).</summary>
    [HttpGet("{imageId:int}/file")]
    public async Task<IActionResult> GetFile(int id, int imageId) =>
        FromResult(await _images.GetFileAsync(CurrentCaller, id, imageId),
            img => PhysicalFile(img.FullPath, img.ContentType));
}
