namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Infrastructure.Extensions;
using MojaSpavalica.Infrastructure.Services;

// Upit se ne čuva u bazi: ide mailom adminu, a klijent dobija potvrdu.
[ApiController]
[Route("api/consultations")]
public class ConsultationsController : ControllerBase
{
    private readonly IEmailSender _email;
    private readonly ShopSettings _shop;
    private readonly ILogger<ConsultationsController> _logger;

    public ConsultationsController(IEmailSender email, IOptions<ShopSettings> shop, ILogger<ConsultationsController> logger)
    {
        _email = email;
        _shop = shop.Value;
        _logger = logger;
    }

    [HttpPost]
    [EnableRateLimiting(ServiceExtensions.PublicFormRateLimit)]
    public async Task<IActionResult> SendRequest([FromBody] ConsultationRequestDto dto)
    {
        var email = dto.Email.Trim();

        // Ako ovo ne uspije, klijent dobija 503 i zna da upit nije stigao.
        var (adminSubject, adminBody) = EmailTemplates.ConsultationForAdmin(dto.FullName, email, dto.Phone, dto.Message);
        await _email.SendAsync(_shop.AdminNotificationEmail, adminSubject, adminBody, replyTo: email);

        try
        {
            var (subject, body) = EmailTemplates.ConsultationConfirmation(dto.FullName);
            await _email.SendAsync(email, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Potvrda upita za konsultacije nije poslana na {Email}.", email);
        }

        return NoContent();
    }
}
