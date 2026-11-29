namespace MojaSpavalica.Application.Services;

using Microsoft.EntityFrameworkCore;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Domain.Enums;

// Kupci i statistika za admin dashboard.
public class AdminService
{
    private readonly AppDbContext _db;

    public AdminService(AppDbContext db) => _db = db;

    // Samo kupci koji imaju bar jednu plaćenu narudžbu.
    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync()
        => await _db.Customers
            .AsNoTracking()
            .Where(c => c.Orders.Any(o => o.Status == OrderStatus.Paid))
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CustomerDto(
                c.Id,
                c.Email,
                c.FullName,
                c.MarketingConsent,
                c.MarketingConsentAt,
                c.CreatedAt,
                c.Orders.Count(o => o.Status == OrderStatus.Paid),
                c.Orders.Where(o => o.Status == OrderStatus.Paid).Sum(o => o.AmountMinor)))
            .ToListAsync();

    public async Task<DashboardDto> GetDashboardAsync()
    {
        var paid = _db.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Paid);

        var sales = await paid
            .GroupBy(o => o.GuideId)
            .Select(g => new { GuideId = g.Key, Sold = g.Count(), RevenueMinor = g.Sum(o => o.AmountMinor) })
            .ToListAsync();

        var titles = await _db.Guides.AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.Title);

        var salesByGuide = sales
            .Select(s => new GuideSalesDto(s.GuideId, titles.GetValueOrDefault(s.GuideId, string.Empty), s.Sold, s.RevenueMinor))
            .OrderByDescending(s => s.Sold)
            .ToList();

        var customers = await paid.Select(o => o.CustomerId).Distinct().CountAsync();
        var pending = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);

        return new DashboardDto(
            salesByGuide.Sum(g => g.Sold),
            salesByGuide.Sum(g => g.RevenueMinor),
            "BAM",
            customers,
            pending,
            salesByGuide);
    }
}
