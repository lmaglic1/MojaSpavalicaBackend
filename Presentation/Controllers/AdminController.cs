namespace MojaSpavalica.Presentation.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Domain.Enums;

[Authorize]
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService _admin;
    private readonly OrderService _orders;

    public AdminController(AdminService admin, OrderService orders)
    {
        _admin = admin;
        _orders = orders;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> GetDashboard()
        => Ok(await _admin.GetDashboardAsync());

    [HttpGet("customers")]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetCustomers()
        => Ok(await _admin.GetCustomersAsync());

    [HttpGet("orders")]
    public async Task<ActionResult<IReadOnlyList<AdminOrderDto>>> GetOrders([FromQuery] OrderStatus? status)
        => Ok(await _orders.GetOrdersAsync(status));
}
