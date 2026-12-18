namespace MojaSpavalica.Application.Services;

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Exceptions;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Domain.Models;

public class GuideService
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    private readonly AppDbContext _db;
    private readonly ShopSettings _shop;

    public GuideService(AppDbContext db, IOptions<ShopSettings> shop)
    {
        _db = db;
        _shop = shop.Value;
    }

    // Na sajtu se prikazuju samo aktivni vodiči koji imaju PDF.
    public async Task<IReadOnlyList<GuideDto>> GetActiveGuidesAsync()
        => await _db.Guides
            .AsNoTracking()
            .Where(g => g.IsActive && g.Files.Any())
            .OrderBy(g => g.CreatedAt)
            .Select(g => new GuideDto(g.Id, g.Title, g.ShortDescription, g.PriceMinor, g.Currency, g.IsPopular))
            .ToListAsync();

    public async Task<IReadOnlyList<AdminGuideDto>> GetAllGuidesAsync()
        => await ProjectToAdminDto(_db.Guides.AsNoTracking().OrderBy(g => g.CreatedAt)).ToListAsync();

    public async Task<AdminGuideDto> GetGuideAsync(Guid id)
        => await ProjectToAdminDto(_db.Guides.AsNoTracking().Where(g => g.Id == id)).SingleOrDefaultAsync()
            ?? throw new NotFoundException("Vodič nije pronađen.");

    public async Task<AdminGuideDto> CreateGuideAsync(GuideForSaveDto dto)
    {
        var now = DateTime.UtcNow;
        var guide = new Guide
        {
            Id = Guid.CreateVersion7(),
            Title = dto.Title.Trim(),
            ShortDescription = dto.ShortDescription.Trim(),
            PriceMinor = dto.PriceMinor,
            Currency = "BAM",
            IsActive = dto.IsActive,
            IsPopular = dto.IsPopular ?? false,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _db.Guides.Add(guide);
        await _db.SaveChangesAsync();

        return await GetGuideAsync(guide.Id);
    }

    public async Task UpdateGuideAsync(Guid id, GuideForSaveDto dto)
    {
        var guide = await _db.Guides.SingleOrDefaultAsync(g => g.Id == id)
            ?? throw new NotFoundException("Vodič nije pronađen.");

        guide.Title = dto.Title.Trim();
        guide.ShortDescription = dto.ShortDescription.Trim();
        guide.PriceMinor = dto.PriceMinor;
        guide.IsActive = dto.IsActive;
        guide.IsPopular = dto.IsPopular ?? guide.IsPopular;
        guide.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }

    // Novi upload postaje aktivni PDF; stari fajlovi ostaju kao historija.
    public async Task<GuideFileInfoDto> UploadFileAsync(Guid guideId, IFormFile file)
    {
        if (!await _db.Guides.AnyAsync(g => g.Id == guideId))
            throw new NotFoundException("Vodič nije pronađen.");

        if (file.Length == 0)
            throw new BadRequestException("Fajl je prazan.");

        if (file.Length > _shop.MaxPdfSizeMb * 1024L * 1024L)
            throw new BadRequestException($"Fajl je veći od {_shop.MaxPdfSizeMb} MB.");

        byte[] content;
        using (var stream = new MemoryStream())
        {
            await file.CopyToAsync(stream);
            content = stream.ToArray();
        }

        if (!content.AsSpan().StartsWith(PdfSignature))
            throw new BadRequestException("Dozvoljen je samo PDF fajl.");

        var fileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = "vodic.pdf";

        var guideFile = new GuideFile
        {
            Id = Guid.CreateVersion7(),
            GuideId = guideId,
            FileName = fileName.Length > 255 ? fileName[^255..] : fileName,
            ContentType = "application/pdf",
            SizeBytes = content.LongLength,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(content)),
            Content = content,
            UploadedAt = DateTime.UtcNow,
        };

        _db.GuideFiles.Add(guideFile);
        await _db.SaveChangesAsync();

        return new GuideFileInfoDto(guideFile.Id, guideFile.FileName, guideFile.SizeBytes, guideFile.Sha256, guideFile.UploadedAt);
    }

    // Isti fajl koji dobija kupac: najnoviji upload.
    public async Task<DownloadFile> GetActiveFileAsync(Guid guideId)
        => await _db.GuideFiles
            .AsNoTracking()
            .Where(f => f.GuideId == guideId)
            .OrderByDescending(f => f.UploadedAt)
            .Select(f => new DownloadFile(f.FileName, f.ContentType, f.Content))
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Vodič nema postavljen PDF.");

    // Projekcija nikad ne učitava sam PDF (Content), samo metapodatke.
    private static IQueryable<AdminGuideDto> ProjectToAdminDto(IQueryable<Guide> query)
        => query.Select(g => new AdminGuideDto(
            g.Id,
            g.Title,
            g.ShortDescription,
            g.PriceMinor,
            g.Currency,
            g.IsActive,
            g.IsPopular,
            g.CreatedAt,
            g.UpdatedAt,
            g.Files
                .OrderByDescending(f => f.UploadedAt)
                .ThenByDescending(f => f.Id)
                .Select(f => new GuideFileInfoDto(f.Id, f.FileName, f.SizeBytes, f.Sha256, f.UploadedAt))
                .FirstOrDefault()));
}
