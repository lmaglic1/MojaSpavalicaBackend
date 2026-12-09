namespace MojaSpavalica.Application.Services;

using Microsoft.EntityFrameworkCore;
using MojaSpavalica.Application.Exceptions;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Domain.Enums;

public record DownloadFile(string FileName, string ContentType, byte[] Content);

public class DownloadService
{
    private readonly AppDbContext _db;

    public DownloadService(AppDbContext db) => _db = db;

    public async Task<DownloadFile> GetFileByTokenAsync(string token)
    {
        var hash = OrderService.HashToken(token);
        var now = DateTime.UtcNow;

        // Brojač se povećava atomski u bazi, pa dva istovremena klika ne mogu preći limit.
        var updated = await _db.Orders
            .Where(o => o.DownloadTokenHash == hash
                && o.Status == OrderStatus.Paid
                && o.DownloadExpiresAt > now
                && o.DownloadCount < o.MaxDownloads)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.DownloadCount, o => o.DownloadCount + 1));

        var order = await _db.Orders
            .AsNoTracking()
            .Where(o => o.DownloadTokenHash == hash)
            .Select(o => new { o.GuideId, o.Status, o.DownloadExpiresAt })
            .SingleOrDefaultAsync()
            ?? throw new NotFoundException("Link za preuzimanje nije ispravan.");

        if (updated == 0)
        {
            if (order.Status != OrderStatus.Paid)
                throw new GoneException("Link za preuzimanje više nije aktivan.");

            if (order.DownloadExpiresAt <= now)
                throw new GoneException("Link za preuzimanje je istekao.");

            throw new GoneException("Iskorišten je maksimalan broj preuzimanja.");
        }

        return await GetLatestGuideFileAsync(order.GuideId);
    }

    public async Task<DownloadFile> GetLatestGuideFileAsync(Guid guideId)
        => await _db.GuideFiles
            .AsNoTracking()
            .Where(f => f.GuideId == guideId)
            .OrderByDescending(f => f.UploadedAt)
            .ThenByDescending(f => f.Id)
            .Select(f => new DownloadFile(f.FileName, f.ContentType, f.Content))
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Fajl vodiča nije pronađen.");
}
