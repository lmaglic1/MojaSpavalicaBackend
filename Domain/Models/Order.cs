namespace MojaSpavalica.Domain.Models;

using MojaSpavalica.Domain.Enums;

public class Order
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public Guid GuideId { get; set; }

    public Guide Guide { get; set; } = null!;

    public string GuideTitleSnapshot { get; set; } = string.Empty;

    public int AmountMinor { get; set; }

    public string Currency { get; set; } = "BAM";

    public OrderStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public MonriMode? MonriMode { get; set; }

    public string? MonriTransactionId { get; set; }

    public DateTime TermsAcceptedAt { get; set; }

    public string TermsVersion { get; set; } = string.Empty;

    public DateTime WithdrawalWaiverAcceptedAt { get; set; }

    public string? DownloadTokenHash { get; set; }

    // Čuva se dok SMTP ne prihvati poruku za kupca.
    public string? PendingDownloadToken { get; set; }

    public bool AdminNotificationPending { get; set; }

    public DateTime? DownloadExpiresAt { get; set; }

    public int MaxDownloads { get; set; }

    public int DownloadCount { get; set; }
}
