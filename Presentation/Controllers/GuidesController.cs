namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Mvc;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;

[ApiController]
[Route("api/guides")]
public class GuidesController : ControllerBase
{
    private readonly GuideService _guides;

    public GuidesController(GuideService guides) => _guides = guides;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GuideDto>>> GetGuides()
        => Ok(await _guides.GetActiveGuidesAsync());
}
