using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using FamkesMakeupCollection.Presentation.Server.Theme;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The pictures that decorate the app, also on the sign-in page.</summary>
[ApiController]
[AllowAnonymous]
[Route("theme")]
public sealed class ThemeController : ControllerBase
{
    private readonly ThemePictures _pictures;

    public ThemeController(ThemePictures pictures)
    {
        _pictures = pictures;
    }

    /// <summary>The picture for a place in the app: one's own when there is one, else the built-in one.</summary>
    [HttpGet("{slot}")]
    [HttpHead("{slot}")]
    public IActionResult GetPicture(string slot)
    {
        if (_pictures.Open(slot) is not { } picture)
            return NotFound();

        // The same URL shows another picture once it is replaced: browsers ask every time whether theirs is still the one.
        Response.Headers[HeaderNames.CacheControl] = "no-cache";
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        var version = new EntityTagHeaderValue($"\"{picture.LastModified.UtcTicks:x}-{picture.Length:x}\"");
        return File(picture.Content, picture.ContentType, picture.LastModified, version);
    }
}
