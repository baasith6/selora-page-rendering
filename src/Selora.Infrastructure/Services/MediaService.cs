using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using Selora.Core.DTOs;
using Selora.Core.Entities;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class MediaService : IMediaService
{
    private static readonly HashSet<string> AllowedImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };

    private static readonly HashSet<string> AllowedSvgTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/svg+xml"
    };

    private readonly SeloraDbContext _db;
    private readonly MediaStorageSettings _settings;

    public MediaService(SeloraDbContext db, IOptions<MediaStorageSettings> settings)
    {
        _db = db;
        _settings = settings.Value;
    }

    public async Task<IReadOnlyList<MediaFileDto>> GetByShopAsync(
        Guid shopId,
        MediaUsageType? usageType = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.MediaFiles.AsNoTracking().Where(m => m.ShopId == shopId);
        if (usageType.HasValue)
        {
            query = query.Where(m => m.UsageType == usageType.Value);
        }

        var files = await query.OrderByDescending(m => m.CreatedAt).ToListAsync(cancellationToken);
        return files.Select(Map).ToList();
    }

    public async Task<MediaFileDto> UploadAsync(
        Guid shopId,
        Stream fileStream,
        string fileName,
        string contentType,
        MediaUsageType usageType,
        string? altText,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.Shops.AnyAsync(s => s.Id == shopId, cancellationToken))
        {
            throw new InvalidOperationException("Shop not found.");
        }

        ValidateContentType(contentType, usageType);

        var uploadRoot = Path.GetFullPath(_settings.UploadPath);
        var shopDir = Path.Combine(uploadRoot, shopId.ToString("N"));
        Directory.CreateDirectory(shopDir);

        var fileId = Guid.NewGuid();
        var storedName = $"{fileId:N}.webp";
        var absolutePath = Path.Combine(shopDir, storedName);
        var relativePath = $"{shopId:N}/{storedName}";
        string? thumbnailRelativePath = null;

        long sizeBytes;
        if (IsRasterImage(contentType))
        {
            using var image = await Image.LoadAsync(fileStream, cancellationToken);
            sizeBytes = await SaveWebpAsync(image, absolutePath, _settings.MaxImageWidth, cancellationToken);
            contentType = "image/webp";

            var thumbName = $"{fileId:N}_thumb.webp";
            var thumbPath = Path.Combine(shopDir, thumbName);
            await SaveWebpAsync(image, thumbPath, _settings.ThumbnailWidth, cancellationToken);
            thumbnailRelativePath = $"{shopId:N}/{thumbName}";
        }
        else
        {
            var extension = GetExtension(contentType, fileName);
            storedName = $"{fileId:N}{extension}";
            absolutePath = Path.Combine(shopDir, storedName);
            relativePath = $"{shopId:N}/{storedName}";

            await using var fs = File.Create(absolutePath);
            await fileStream.CopyToAsync(fs, cancellationToken);
            sizeBytes = fs.Length;
        }

        var media = new MediaFile
        {
            Id = fileId,
            ShopId = shopId,
            FileName = Path.GetFileName(fileName),
            StoragePath = relativePath.Replace('\\', '/'),
            ThumbnailPath = thumbnailRelativePath?.Replace('\\', '/'),
            ContentType = contentType,
            SizeBytes = sizeBytes,
            UsageType = usageType,
            AltText = altText?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.MediaFiles.Add(media);
        await _db.SaveChangesAsync(cancellationToken);

        return Map(media);
    }

    public async Task<MediaFileDto?> UpdateAsync(Guid id, UpdateMediaRequest request, CancellationToken cancellationToken = default)
    {
        var media = await _db.MediaFiles.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (media is null)
        {
            return null;
        }

        media.UsageType = request.UsageType;
        media.AltText = request.AltText?.Trim();
        await _db.SaveChangesAsync(cancellationToken);
        return Map(media);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var media = await _db.MediaFiles.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (media is null)
        {
            return false;
        }

        DeleteIfExists(Path.Combine(Path.GetFullPath(_settings.UploadPath), media.StoragePath.Replace('/', Path.DirectorySeparatorChar)));
        if (!string.IsNullOrWhiteSpace(media.ThumbnailPath))
        {
            DeleteIfExists(Path.Combine(Path.GetFullPath(_settings.UploadPath), media.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar)));
        }

        _db.MediaFiles.Remove(media);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static async Task<long> SaveWebpAsync(
        Image image,
        string outputPath,
        int maxWidth,
        CancellationToken cancellationToken)
    {
        var working = image;
        if (image.Width > maxWidth)
        {
            working = image.Clone(ctx => ctx.Resize(new ResizeOptions
            {
                Size = new Size(maxWidth, 0),
                Mode = ResizeMode.Max
            }));
        }

        await using var fs = File.Create(outputPath);
        await working.SaveAsync(fs, new WebpEncoder { Quality = 85 }, cancellationToken);
        var length = fs.Length;

        if (!ReferenceEquals(working, image))
        {
            working.Dispose();
        }

        return length;
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void ValidateContentType(string contentType, MediaUsageType usageType)
    {
        if (AllowedImageTypes.Contains(contentType))
        {
            return;
        }

        if (usageType == MediaUsageType.Logo && AllowedSvgTypes.Contains(contentType))
        {
            return;
        }

        throw new InvalidOperationException($"File type '{contentType}' is not allowed.");
    }

    private static bool IsRasterImage(string contentType) => AllowedImageTypes.Contains(contentType);

    private static string GetExtension(string contentType, string fileName)
    {
        return contentType switch
        {
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/svg+xml" => ".svg",
            _ => Path.GetExtension(fileName)
        };
    }

    private MediaFileDto Map(MediaFile media)
    {
        var baseUrl = _settings.PublicBaseUrl.TrimEnd('/');
        return new MediaFileDto(
            media.Id,
            media.ShopId,
            media.FileName,
            $"{baseUrl}/{media.StoragePath}",
            string.IsNullOrWhiteSpace(media.ThumbnailPath) ? null : $"{baseUrl}/{media.ThumbnailPath}",
            media.ContentType,
            media.SizeBytes,
            media.UsageType,
            media.AltText,
            media.CreatedAt);
    }
}
