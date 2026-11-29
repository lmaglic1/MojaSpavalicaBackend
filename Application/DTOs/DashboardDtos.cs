namespace MojaSpavalica.Application.DTOs;

public record DashboardDto(
    int GuidesSold,
    int RevenueMinor,
    string Currency,
    int Customers,
    int PendingOrders,
    IReadOnlyList<GuideSalesDto> SalesByGuide);

public record GuideSalesDto(
    Guid GuideId,
    string Title,
    int Sold,
    int RevenueMinor);
