namespace MojaSpavalica.Application.Services;

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Exceptions;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Domain.Enums;
using MojaSpavalica.Domain.Models;
using MojaSpavalica.Infrastructure.Services;

public class OrderService
{
    private const string OrderNumberAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly AppDbContext _db;
    private readonly IEmailSender _email;
    private readonly ShopSettings _shop;
    private readonly ILogger<OrderService> _logger;

    public OrderService(AppDbContext db, IEmailSender email, IOptions<ShopSettings> shop, ILogger<OrderService> logger)
    {
        _db = db;
        _email = email;
        _shop = shop.Value;
        _logger = logger;
    }

    public static string HashToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // Korak 1 kupovine: kupac popuni formu, nastaje Pending narudžba.
    // Nakon ovoga frontend šalje kupca na Monri (dodaje se zajedno kasnije).
    public async Task<OrderCreatedDto> CreateOrderAsync(OrderForCreationDto dto)
    {
        if (!dto.TermsAccepted)
            throw new BadRequestException("Potrebno je prihvatiti uslove kupovine.");

        if (!dto.WithdrawalWaiverAccepted)
            throw new BadRequestException("Potrebno je potvrditi da isporuka počinje odmah i da time gubite pravo na odustanak.");

        var guide = await _db.Guides
            .AsNoTracking()
            .Where(g => g.Id == dto.GuideId && g.IsActive && g.Files.Any())
            .Select(g => new { g.Id, g.Title, g.PriceMinor, g.Currency })
            .SingleOrDefaultAsync()
            ?? throw new NotFoundException("Vodič nije pronađen ili trenutno nije dostupan.");

        var now = DateTime.UtcNow;
        var email = dto.Email.Trim().ToLowerInvariant();

        var customer = await _db.Customers.SingleOrDefaultAsync(c => c.Email == email);
        if (customer is null)
        {
            customer = new Customer { Id = Guid.CreateVersion7(), Email = email, CreatedAt = now };
            _db.Customers.Add(customer);
        }

        customer.FullName = dto.FullName.Trim();

        // Pristanak se samo dodaje; povlačenje pristanka je posebna radnja.
        if (dto.MarketingConsent && !customer.MarketingConsent)
        {
            customer.MarketingConsent = true;
            customer.MarketingConsentAt = now;
        }

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            OrderNumber = GenerateOrderNumber(now),
            Customer = customer,
            GuideId = guide.Id,
            GuideTitleSnapshot = guide.Title,
            AmountMinor = guide.PriceMinor,
            Currency = guide.Currency,
            Status = OrderStatus.Pending,
            CreatedAt = now,
            TermsAcceptedAt = now,
            TermsVersion = _shop.TermsVersion,
            WithdrawalWaiverAcceptedAt = now,
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return new OrderCreatedDto(order.OrderNumber, order.AmountMinor, order.Currency, order.Status);
    }

    public async Task<OrderStatusDto> GetOrderStatusAsync(string orderNumber)
        => await _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderNumber == orderNumber)
            .Select(o => new OrderStatusDto(o.OrderNumber, o.GuideTitleSnapshot, o.AmountMinor, o.Currency, o.Status))
            .SingleOrDefaultAsync()
            ?? throw new NotFoundException("Narudžba nije pronađena.");

    public async Task<IReadOnlyList<AdminOrderDto>> GetOrdersAsync(OrderStatus? status)
    {
        var query = _db.Orders.AsNoTracking();

        if (status is not null)
            query = query.Where(o => o.Status == status);

        return await query
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new AdminOrderDto(
                o.Id,
                o.OrderNumber,
                o.Customer.Email,
                o.Customer.FullName,
                o.GuideTitleSnapshot,
                o.AmountMinor,
                o.Currency,
                o.Status,
                o.CreatedAt,
                o.PaidAt,
                o.DownloadCount,
                o.MaxDownloads,
                o.DownloadExpiresAt))
            .ToListAsync();
    }

    // Korak 2 kupovine: plaćanje potvrđeno. Ovo će pozivati Monri callback.
    // Prihvata i Expired, jer uplata može stići nakon isteka sata.
    // Idempotentno: ako je narudžba već plaćena, ne radi ništa.
    public async Task MarkOrderAsPaidAsync(string orderNumber)
    {
        var order = await _db.Orders
            .Include(o => o.Customer)
            .SingleOrDefaultAsync(o => o.OrderNumber == orderNumber)
            ?? throw new NotFoundException("Narudžba nije pronađena.");

        if (order.Status == OrderStatus.Paid)
            return;

        if (order.Status == OrderStatus.Refunded)
            throw new BadRequestException("Narudžba je refundirana.");

        var now = DateTime.UtcNow;
        var token = GenerateDownloadToken();

        order.Status = OrderStatus.Paid;
        order.PaidAt = now;
        order.DownloadTokenHash = HashToken(token);
        order.DownloadExpiresAt = now.AddDays(_shop.DownloadLinkValidDays);
        order.MaxDownloads = _shop.MaxDownloads;
        order.DownloadCount = 0;

        await _db.SaveChangesAsync();

        await SendPurchaseEmailsAsync(order, token);
    }

    // Pending narudžbe starije od PendingOrderExpiryMinutes postaju Expired.
    public async Task<int> ExpireStalePendingOrdersAsync()
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-_shop.PendingOrderExpiryMinutes);

        return await _db.Orders
            .Where(o => o.Status == OrderStatus.Pending && o.CreatedAt < cutoff)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Expired));
    }

    private static string GenerateDownloadToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private static string GenerateOrderNumber(DateTime now)
    {
        var suffix = RandomNumberGenerator.GetString(OrderNumberAlphabet, 6);
        return $"MS-{now:yyMMdd}-{suffix}";
    }

    // Plaćanje je već zabilježeno, pa greška u slanju maila ne smije oboriti zahtjev.
    private async Task SendPurchaseEmailsAsync(Order order, string token)
    {
        var downloadUrl = $"{_shop.DownloadLinkBaseUrl.TrimEnd('/')}/{token}";

        try
        {
            var (subject, body) = EmailTemplates.DownloadLink(
                order.Customer.FullName,
                order.GuideTitleSnapshot,
                order.OrderNumber,
                downloadUrl,
                order.DownloadExpiresAt!.Value,
                order.MaxDownloads);
            await _email.SendAsync(order.Customer.Email, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kupcu nije poslan link za narudžbu {OrderNumber}.", order.OrderNumber);
        }

        if (string.IsNullOrWhiteSpace(_shop.AdminNotificationEmail))
            return;

        try
        {
            var (subject, body) = EmailTemplates.PurchaseNotificationForAdmin(
                order.OrderNumber,
                order.GuideTitleSnapshot,
                order.Customer.FullName,
                order.Customer.Email,
                order.AmountMinor,
                order.Currency);
            await _email.SendAsync(_shop.AdminNotificationEmail, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Adminu nije poslano obavještenje za narudžbu {OrderNumber}.", order.OrderNumber);
        }
    }
}
