namespace MojaSpavalica.Application.DTOs;

public record CustomerDto(
    Guid Id,
    string Email,
    string FullName,
    bool MarketingConsent,
    DateTime? MarketingConsentAt,
    DateTime CreatedAt,
    int PaidOrdersCount,
    int TotalSpentMinor);
