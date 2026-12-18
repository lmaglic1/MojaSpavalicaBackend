namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;

[Authorize]
[ApiController]
[Route("api/admin/guides")]
public class AdminGuidesController : ControllerBase
{
    private const long MaxUploadBytes = 60 * 1024 * 1024;

    private readonly GuideService _guides;

    public AdminGuidesController(GuideService guides) => _guides = guides;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminGuideDto>>> GetGuides()
        => Ok(await _guides.GetAllGuidesAsync());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AdminGuideDto>> GetGuide(Guid id)
        => Ok(await _guides.GetGuideAsync(id));

    [HttpPost]
    public async Task<ActionResult<AdminGuideDto>> CreateGuide([FromBody] GuideForSaveDto dto)
    {
        var guide = await _guides.CreateGuideAsync(dto);
        return CreatedAtAction(nameof(GetGuide), new { id = guide.Id }, guide);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateGuide(Guid id, [FromBody] GuideForSaveDto dto)
    {
        await _guides.UpdateGuideAsync(id, dto);
        return NoContent();
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> GetFile(Guid id, [FromServices] DownloadService downloads)
    {
        var file = await downloads.GetLatestGuideFileAsync(id);
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }

    // multipart/form-data, polje "file". Tačan limit je Shop:MaxPdfSizeMb.
    [HttpPost("{id:guid}/file")]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<ActionResult<GuideFileInfoDto>> UploadFile(Guid id, IFormFile file)
        => Ok(await _guides.UploadFileAsync(id, file));
}
