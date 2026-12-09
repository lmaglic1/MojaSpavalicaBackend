namespace MojaSpavalica.Domain.Models;

public class Guide
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string ShortDescription { get; set; } = string.Empty;

    // Cijena u feninzima (29 KM = 2900).
    public int PriceMinor { get; set; }

    public string Currency { get; set; } = "BAM";

    public bool IsActive { get; set; }

    public bool IsPopular { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<GuideFile> Files { get; set; } = [];

    public ICollection<Order> Orders { get; set; } = [];
}
