namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Infrastructure.Extensions;

[ApiController]
[Route("api/downloads")]
public class DownloadsController : ControllerBase
{
    private readonly DownloadService _downloads;

    public DownloadsController(DownloadService downloads) => _downloads = downloads;

    // Link iz maila kupcu. Svaki poziv troši jedno preuzimanje.
    [HttpGet("{token}")]
    [EnableRateLimiting(ServiceExtensions.DownloadRateLimit)]
    public async Task<IActionResult> Download(string token)
    {
        var file = await _downloads.GetFileByTokenAsync(token);

        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }
}
