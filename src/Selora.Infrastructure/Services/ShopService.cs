using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Selora.Core.Constants;
using Selora.Core.DTOs;
using Selora.Core.Entities;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Core.Services;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class ShopService : IShopService
{
    private readonly SeloraDbContext _db;
    private readonly SiteGeneratorSettings _settings;

    public ShopService(SeloraDbContext db, IOptions<SiteGeneratorSettings> settings)
    {
        _db = db;
        _settings = settings.Value;
    }

    public async Task<IReadOnlyList<ShopListItemDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Shops
            .AsNoTracking()
            .Include(s => s.Theme)
            .Where(s => s.Status != ShopStatus.Archived)
            .OrderByDescending(s => s.UpdatedAt)
            .Select(s => new ShopListItemDto(
                s.Id,
                s.ShopName,
                s.Slug,
                s.Theme.ThemeName,
                s.Status,
                s.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<ShopDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops
            .AsNoTracking()
            .Include(s => s.Theme)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        return shop is null ? null : MapToDetail(shop);
    }

    public async Task<ShopDetailDto> CreateAsync(CreateShopRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureThemeExistsAsync(request.ThemeId, cancellationToken);

        var slugInput = string.IsNullOrWhiteSpace(request.Slug)
            ? SlugValidator.GenerateFromName(request.ShopName)
            : request.Slug;

        var slugResult = await ValidateSlugAsync(slugInput, cancellationToken: cancellationToken);
        if (!slugResult.IsValid)
        {
            throw new InvalidOperationException(slugResult.Error ?? "Invalid slug.");
        }

        var now = DateTime.UtcNow;
        var shop = new Shop
        {
            Id = Guid.NewGuid(),
            ShopName = request.ShopName.Trim(),
            Slug = slugResult.NormalizedSlug!,
            ThemeId = request.ThemeId,
            Phone = request.Phone?.Trim(),
            WhatsappNumber = request.WhatsappNumber?.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            GoogleMapsUrl = request.GoogleMapsUrl?.Trim(),
            FacebookUrl = request.FacebookUrl?.Trim(),
            InstagramUrl = request.InstagramUrl?.Trim(),
            TikTokUrl = request.TikTokUrl?.Trim(),
            Description = request.Description?.Trim(),
            WhatsappMessageTemplate = request.WhatsappMessageTemplate?.Trim()
                ?? "Hi, I'm interested in {productName} priced at {price}.",
            Status = ShopStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var (title, pageSlug, pageType, order) in DefaultPageDefinitions.Pages)
        {
            shop.Pages.Add(new Page
            {
                Id = Guid.NewGuid(),
                PageType = pageType,
                Title = title,
                Slug = pageSlug,
                ContentJson = "{}",
                SortOrder = order,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        _db.Shops.Add(shop);
        await _db.SaveChangesAsync(cancellationToken);

        await _db.Entry(shop).Reference(s => s.Theme).LoadAsync(cancellationToken);
        return MapToDetail(shop);
    }

    public async Task<ShopDetailDto?> UpdateAsync(Guid id, UpdateShopRequest request, CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops.Include(s => s.Theme).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (shop is null)
        {
            return null;
        }

        await EnsureThemeExistsAsync(request.ThemeId, cancellationToken);

        var slugResult = await ValidateSlugAsync(request.Slug, id, cancellationToken);
        if (!slugResult.IsValid)
        {
            throw new InvalidOperationException(slugResult.Error ?? "Invalid slug.");
        }

        shop.ShopName = request.ShopName.Trim();
        shop.Slug = slugResult.NormalizedSlug!;
        shop.ThemeId = request.ThemeId;
        shop.LogoUrl = request.LogoUrl?.Trim();
        shop.BannerImageUrl = request.BannerImageUrl?.Trim();
        shop.Phone = request.Phone?.Trim();
        shop.WhatsappNumber = request.WhatsappNumber?.Trim();
        shop.Email = request.Email?.Trim();
        shop.Address = request.Address?.Trim();
        shop.GoogleMapsUrl = request.GoogleMapsUrl?.Trim();
        shop.FacebookUrl = request.FacebookUrl?.Trim();
        shop.InstagramUrl = request.InstagramUrl?.Trim();
        shop.TikTokUrl = request.TikTokUrl?.Trim();
        shop.Description = request.Description?.Trim();
        shop.OpeningHoursJson = request.OpeningHoursJson;
        shop.WhatsappMessageTemplate = request.WhatsappMessageTemplate?.Trim();
        shop.Status = request.Status;
        shop.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(shop).Reference(s => s.Theme).LoadAsync(cancellationToken);

        return MapToDetail(shop);
    }

    public async Task<bool> ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (shop is null)
        {
            return false;
        }

        shop.Status = ShopStatus.Archived;
        shop.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<SlugValidationResult> ValidateSlugAsync(
        string slug,
        Guid? excludeShopId = null,
        CancellationToken cancellationToken = default)
    {
        var result = SlugValidator.Validate(slug);
        if (!result.IsValid)
        {
            return result;
        }

        var exists = await _db.Shops.AnyAsync(
            s => s.Slug == result.NormalizedSlug && s.Id != excludeShopId,
            cancellationToken);

        if (exists)
        {
            return new SlugValidationResult(false, result.NormalizedSlug, "This slug is already in use.");
        }

        return result;
    }

    private async Task EnsureThemeExistsAsync(Guid themeId, CancellationToken cancellationToken)
    {
        var theme = await _db.Themes
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == themeId && t.IsActive, cancellationToken);

        if (theme is null)
        {
            throw new InvalidOperationException("Selected theme is not available.");
        }

        var themesRoot = ThemeAvailability.ResolveThemesRoot(_settings);
        if (!ThemeAvailability.IsThemeAvailable(themesRoot, theme.ThemeKey))
        {
            throw new InvalidOperationException($"Theme '{theme.ThemeKey}' has no template files installed.");
        }
    }

    private static ShopDetailDto MapToDetail(Shop shop) => new(
        shop.Id,
        shop.ShopName,
        shop.Slug,
        shop.ThemeId,
        shop.Theme.ThemeName,
        shop.LogoUrl,
        shop.BannerImageUrl,
        shop.Phone,
        shop.WhatsappNumber,
        shop.Email,
        shop.Address,
        shop.GoogleMapsUrl,
        shop.FacebookUrl,
        shop.InstagramUrl,
        shop.TikTokUrl,
        shop.Description,
        shop.OpeningHoursJson,
        shop.WhatsappMessageTemplate,
        shop.Status,
        shop.CreatedAt,
        shop.UpdatedAt);
}
