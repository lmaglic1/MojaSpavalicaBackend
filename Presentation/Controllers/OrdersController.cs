namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Exceptions;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Infrastructure.Extensions;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orders;
    private readonly IWebHostEnvironment _env;
    private readonly MonriService _monri;

    public OrdersController(OrderService orders, IWebHostEnvironment env, MonriService monri)
    {
        _orders = orders;
        _env = env;
        _monri = monri;
    }

    [HttpPost]
    [EnableRateLimiting(ServiceExtensions.PublicFormRateLimit)]
    public async Task<ActionResult<OrderCreatedDto>> CreateOrder([FromBody] OrderForCreationDto dto)
    {
        if (!_monri.IsEnabled && !_env.IsDevelopment())
            throw new ServiceUnavailableException("Online plaćanje trenutno nije dostupno.");

        var order = await _orders.CreateOrderAsync(dto);
        return CreatedAtAction(nameof(GetOrderStatus), new { orderNumber = order.OrderNumber }, order);
    }

    [HttpGet("{orderNumber}")]
    public async Task<ActionResult<OrderStatusDto>> GetOrderStatus(string orderNumber)
        => Ok(await _orders.GetOrderStatusAsync(orderNumber));

    // Lokalna simulacija je dostupna samo dok je Monri isključen.
    [HttpPost("{orderNumber}/dev-mark-paid")]
    public async Task<IActionResult> DevMarkPaid(string orderNumber)
    {
        if (!_env.IsDevelopment() || _monri.IsEnabled)
            return NotFound();

        await _orders.MarkOrderAsPaidAsync(orderNumber);
        return NoContent();
    }
}
