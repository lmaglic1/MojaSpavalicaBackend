namespace MojaSpavalica.Domain.Models;

// Aktivan fajl za vodič je zadnji uploadovani (najnoviji UploadedAt).
public class GuideFile
{
    public Guid Id { get; set; }

    public Guid GuideId { get; set; }

    public Guide Guide { get; set; } = null!;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/pdf";

    public long SizeBytes { get; set; }

    public string Sha256 { get; set; } = string.Empty;

    public byte[] Content { get; set; } = [];

    public DateTime UploadedAt { get; set; }
}
