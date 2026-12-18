namespace MojaSpavalica.Application.DTOs;

using System.ComponentModel.DataAnnotations;
using MojaSpavalica.Domain.Enums;

// Podaci iz forme za kupovinu.
public record OrderForCreationDto(
    Guid GuideId,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    bool MarketingConsent,
    bool TermsAccepted,
    bool WithdrawalWaiverAccepted,
    MonriBillingDto? Billing = null,
    int? ExpectedAmountMinor = null,
    string? ExpectedCurrency = null);

public record OrderCreatedDto(
    string OrderNumber,
    int AmountMinor,
    string Currency,
    OrderStatus Status,
    MonriFormDto? Payment = null);

// Ono što kupac vidi nakon povratka sa plaćanja.
public record OrderStatusDto(
    string OrderNumber,
    string GuideTitle,
    int AmountMinor,
    string Currency,
    OrderStatus Status,
    MonriMode? PaymentMode);

public record AdminOrderDto(
    Guid Id,
    string OrderNumber,
    string CustomerEmail,
    string CustomerFullName,
    string GuideTitle,
    int AmountMinor,
    string Currency,
    OrderStatus Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    int DownloadCount,
    int MaxDownloads,
    DateTime? DownloadExpiresAt,
    string? MonriTransactionId);
