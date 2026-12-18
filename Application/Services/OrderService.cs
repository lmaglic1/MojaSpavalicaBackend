namespace MojaSpavalica.Application.Services;

using System.Buffers.Text;
using System.Globalization;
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
    private readonly MonriService _monri;
    private readonly ILogger<OrderService> _logger;

    public OrderService(AppDbContext db, IEmailSender email, IOptions<ShopSettings> shop, MonriService monri, ILogger<OrderService> logger)
    {
        _db = db;
        _email = email;
        _shop = shop.Value;
        _monri = monri;
        _logger = logger;
    }

    public static string HashToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // Korak 1 kupovine: kupac popuni formu, nastaje Pending narudžba.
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
            MonriMode = _monri.IsEnabled ? _monri.Mode : null,
        };

        var payment = _monri.IsEnabled ? _monri.CreateForm(order, dto) : null;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return new OrderCreatedDto(order.OrderNumber, order.AmountMinor, order.Currency, order.Status, payment);
    }

    public async Task<OrderStatusDto> GetOrderStatusAsync(string orderNumber)
        => await _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderNumber == orderNumber)
            .Select(o => new OrderStatusDto(o.OrderNumber, o.GuideTitleSnapshot, o.AmountMinor, o.Currency, o.Status, o.MonriMode))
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
                o.DownloadExpiresAt,
                o.MonriTransactionId))
            .ToListAsync();
    }

    public Task MarkOrderAsPaidAsync(string orderNumber)
        => SetPaidAsync(orderNumber, _db.Orders.Where(o => o.MonriMode == null), null);

    public Task ConfirmMonriPurchaseAsync(MonriCallbackDto payment, MonriMode mode)
    {
        var transactionId = payment.Id.ToString(CultureInfo.InvariantCulture);
        var matchingOrders = _db.Orders.Where(o => o.MonriMode == mode
            && o.AmountMinor == payment.Amount && o.Currency == payment.Currency);
        return SetPaidAsync(payment.OrderNumber, matchingOrders, transactionId);
    }

    public async Task RetryPurchaseEmailsAsync(CancellationToken cancellationToken)
    {
        var orderNumbers = await _db.Orders
            .Where(o => o.Status == OrderStatus.Paid
                && (o.PendingDownloadToken != null || o.AdminNotificationPending))
            .OrderBy(o => o.PaidAt)
            .Select(o => o.OrderNumber)
            .ToListAsync(cancellationToken);

        foreach (var orderNumber in orderNumbers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await SendPendingPurchaseEmailsAsync(orderNumber);
        }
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

    // Uplata može stići i nakon isteka narudžbe.
    private async Task SetPaidAsync(string orderNumber, IQueryable<Order> matchingOrders, string? transactionId)
    {
        var now = DateTime.UtcNow;
        var token = GenerateDownloadToken();
        var hash = HashToken(token);
        var expiresAt = now.AddDays(_shop.DownloadLinkValidDays);
        var notifyAdmin = !string.IsNullOrWhiteSpace(_shop.AdminNotificationEmail);

        var orderQuery = matchingOrders.Where(o => o.OrderNumber == orderNumber);
        var updated = await orderQuery
            .Where(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Expired)
            .ExecuteUpdateAsync(update => update
                .SetProperty(o => o.Status, OrderStatus.Paid)
                .SetProperty(o => o.MonriTransactionId, transactionId)
                .SetProperty(o => o.PaidAt, now)
                .SetProperty(o => o.DownloadTokenHash, hash)
                .SetProperty(o => o.PendingDownloadToken, token)
                .SetProperty(o => o.DownloadExpiresAt, expiresAt)
                .SetProperty(o => o.MaxDownloads, _shop.MaxDownloads)
                .SetProperty(o => o.DownloadCount, 0)
                .SetProperty(o => o.AdminNotificationPending, notifyAdmin));

        if (updated == 0 && !await orderQuery.AnyAsync(o =>
            o.Status == OrderStatus.Paid && o.MonriTransactionId == transactionId))
        {
            if (transactionId is null)
            {
                var order = await GetOrderStatusAsync(orderNumber);
                if (order.Status == OrderStatus.Refunded)
                    throw new BadRequestException("Narudžba je refundirana.");
            }

            throw new BadRequestException("Potvrda plaćanja ne odgovara narudžbi.");
        }

        await SendPendingPurchaseEmailsAsync(orderNumber);
    }

    private async Task SendPendingPurchaseEmailsAsync(string orderNumber)
    {
        // Zaključavanje reda sprečava paralelno slanje poruka za istu narudžbu.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var orders = await _db.Orders
            .FromSqlInterpolated($"""
                SELECT * FROM "Orders"
                WHERE "OrderNumber" = {orderNumber}
                  AND "Status" = 'Paid'
                  AND ("PendingDownloadToken" IS NOT NULL OR "AdminNotificationPending")
                FOR UPDATE
                """)
            .ToListAsync();
        var order = orders.SingleOrDefault();
        if (order is null)
            return;

        await _db.Entry(order).Reference(o => o.Customer).LoadAsync();

        if (order.PendingDownloadToken is { } token)
        {
            var expiresAt = order.DownloadExpiresAt!.Value;
            if (expiresAt <= DateTime.UtcNow)
                expiresAt = DateTime.UtcNow.AddDays(_shop.DownloadLinkValidDays);

            var downloadUrl = $"{_shop.DownloadLinkBaseUrl.TrimEnd('/')}/{token}";
            var (subject, body) = EmailTemplates.DownloadLink(
                order.Customer.FullName,
                order.GuideTitleSnapshot,
                order.OrderNumber,
                downloadUrl,
                expiresAt,
                order.MaxDownloads);

            if (await TrySendPurchaseEmailAsync(order, order.Customer.Email, subject, body))
            {
                order.DownloadExpiresAt = expiresAt;
                order.PendingDownloadToken = null;
            }
        }

        if (order.AdminNotificationPending && !string.IsNullOrWhiteSpace(_shop.AdminNotificationEmail))
        {
            var (subject, body) = EmailTemplates.PurchaseNotificationForAdmin(
                order.OrderNumber,
                order.GuideTitleSnapshot,
                order.Customer.FullName,
                order.Customer.Email,
                order.AmountMinor,
                order.Currency);
            if (await TrySendPurchaseEmailAsync(order, _shop.AdminNotificationEmail, subject, body))
                order.AdminNotificationPending = false;
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task<bool> TrySendPurchaseEmailAsync(Order order, string recipient, string subject, string body)
    {
        try
        {
            await _email.SendAsync(recipient, subject, body);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nije poslan mail za narudžbu {OrderNumber}.", order.OrderNumber);
            return false;
        }
    }
}
