using EventHero.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Report photos are private in the API (they need the token).
// The website asks the API with the user's token and passes the photo to the browser, so <img src> just works.
[Authorize]
public class PhotosController : AppController
{
    public PhotosController(ApiClient api) : base(api) { }

    [HttpGet("/photos/{incidentId:int}/{imageId:int}")]
    public async Task<IActionResult> Get(int incidentId, int imageId)
    {
        var response = await Api.GetRawAsync($"api/incidents/{incidentId}/images/{imageId}/file");
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
            return NotFound();
        }
        HttpContext.Response.RegisterForDispose(response);
        Response.Headers.CacheControl = "private, max-age=3600";
        return File(await response.Content.ReadAsStreamAsync(), response.Content.Headers.ContentType?.MediaType ?? "image/jpeg");
    }
}
