namespace MojaSpavalica.Application.ConfigurationModels;

public class ShopSettings
{
    public const string Section = "Shop";

    // Adresa na koju stižu obavještenja o kupovinama i upitima za konsultacije.
    public string AdminNotificationEmail { get; set; } = string.Empty;

    // Na ovu adresu se dodaje token, npr. https://api.mojaspavalica.ba/api/downloads/{token}
    public string DownloadLinkBaseUrl { get; set; } = string.Empty;

    public int DownloadLinkValidDays { get; set; } = 7;

    public int MaxDownloads { get; set; } = 5;

    public int PendingOrderExpiryMinutes { get; set; } = 60;

    public int MaxPdfSizeMb { get; set; } = 30;

    // Verzija uslova kupovine koja se trenutno prikazuje kupcu.
    public string TermsVersion { get; set; } = "1.0";
}
