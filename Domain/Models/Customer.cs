namespace MojaSpavalica.Domain.Models;

public class Customer
{
    public Guid Id { get; set; }

    // Uvijek malim slovima, jedinstven.
    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public bool MarketingConsent { get; set; }

    public DateTime? MarketingConsentAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<Order> Orders { get; set; } = [];
}
