namespace MojaSpavalica.Presentation.Controllers;

using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;

[ApiController]
[Route("api/payments/monri")]
public class MonriController : ControllerBase
{
    private readonly MonriService _monri;
    private readonly OrderService _orders;

    public MonriController(MonriService monri, OrderService orders)
    {
        _monri = monri;
        _orders = orders;
    }

    [HttpGet("mode")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult GetMode([FromServices] IWebHostEnvironment environment)
        => Ok(new { mode = _monri.Mode, canCheckout = _monri.IsEnabled || environment.IsDevelopment() });

    [HttpGet("return")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Return([FromQuery(Name = "order_number")] string? orderNumber)
    {
        if (!_monri.IsEnabled)
            return NotFound();

        if (string.IsNullOrEmpty(orderNumber) || orderNumber.Length > 32
            || !orderNumber.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
            return BadRequest();

        // Povratak iz preglednika samo otvara stranicu narudžbe.
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return Redirect(_monri.OrderPageUrl(orderNumber));
    }

    [HttpPost("callback")]
    [RequestSizeLimit(16 * 1024)]
    public async Task<IActionResult> Callback()
    {
        if (!_monri.IsEnabled)
            return NotFound();

        using var body = new MemoryStream();
        await Request.Body.CopyToAsync(body, HttpContext.RequestAborted);
        var bytes = body.ToArray();
        var authorization = Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(authorization))
            authorization = Request.Headers["http_authorization"].ToString();

        if (!_monri.HasValidCallbackSignature(authorization, bytes))
            return Unauthorized();

        MonriCallbackDto? payment;
        try
        {
            payment = JsonSerializer.Deserialize<MonriCallbackDto>(bytes);
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        if (payment is null || payment.Id <= 0 || string.IsNullOrWhiteSpace(payment.OrderNumber)
            || payment.OrderNumber.Length > 32 || payment.Amount < 100 || string.IsNullOrWhiteSpace(payment.Currency)
            || payment.TransactionType != "purchase" || payment.Status != "approved" || payment.ResponseCode != "0000")
            return BadRequest();

        await _orders.ConfirmMonriPurchaseAsync(payment, _monri.Mode);
        return Ok();
    }
}
