namespace MojaSpavalica.Application.DTOs;

using System.ComponentModel.DataAnnotations;

// Javna kartica vodiča.
public record GuideDto(
    Guid Id,
    string Title,
    string ShortDescription,
    int PriceMinor,
    string Currency,
    bool IsPopular);

// Admin pregled vodiča, uključujući neaktivne i podatke o aktivnom PDF-u.
public record AdminGuideDto(
    Guid Id,
    string Title,
    string ShortDescription,
    int PriceMinor,
    string Currency,
    bool IsActive,
    bool IsPopular,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    GuideFileInfoDto? ActiveFile);

public record GuideFileInfoDto(
    Guid Id,
    string FileName,
    long SizeBytes,
    string Sha256,
    DateTime UploadedAt);

public record GuideForSaveDto(
    [Required, StringLength(150, MinimumLength = 1)] string Title,
    [Required, StringLength(1000, MinimumLength = 1)] string ShortDescription,
    [Range(1, 10_000_000)] int PriceMinor,
    bool IsActive,
    bool? IsPopular = null);
