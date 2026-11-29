namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Infrastructure.Extensions;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("login")]
    [EnableRateLimiting(ServiceExtensions.LoginRateLimit)]
    public async Task<ActionResult<TokenDto>> Login([FromBody] LoginDto dto)
        => Ok(await _auth.LoginAsync(dto));
}
