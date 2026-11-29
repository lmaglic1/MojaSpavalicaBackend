namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Infrastructure.Extensions;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orders;
    private readonly IWebHostEnvironment _env;

    public OrdersController(OrderService orders, IWebHostEnvironment env)
    {
        _orders = orders;
        _env = env;
    }

    [HttpPost]
    [EnableRateLimiting(ServiceExtensions.PublicFormRateLimit)]
    public async Task<ActionResult<OrderCreatedDto>> CreateOrder([FromBody] OrderForCreationDto dto)
    {
        var order = await _orders.CreateOrderAsync(dto);
        return CreatedAtAction(nameof(GetOrderStatus), new { orderNumber = order.OrderNumber }, order);
    }

    [HttpGet("{orderNumber}")]
    public async Task<ActionResult<OrderStatusDto>> GetOrderStatus(string orderNumber)
        => Ok(await _orders.GetOrderStatusAsync(orderNumber));

    // SAMO ZA RAZVOJ: simulira uspješno plaćanje dok Monri nije integrisan.
    // U produkciji vraća 404. Obrisati kad Monri callback bude gotov.
    [HttpPost("{orderNumber}/dev-mark-paid")]
    public async Task<IActionResult> DevMarkPaid(string orderNumber)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        await _orders.MarkOrderAsPaidAsync(orderNumber);
        return NoContent();
    }
}
