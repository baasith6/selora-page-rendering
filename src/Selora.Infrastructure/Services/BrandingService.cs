using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;
using Selora.Core.Models;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class BrandingService : IBrandingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SeloraDbContext _db;
    private readonly CssSanitizerService _cssSanitizer;
    private readonly ThemeManifestService _themeManifest;

    public BrandingService(
        SeloraDbContext db,
        CssSanitizerService cssSanitizer,
        ThemeManifestService themeManifest)
    {
        _db = db;
        _cssSanitizer = cssSanitizer;
        _themeManifest = themeManifest;
    }

    public async Task<ShopBrandingDto?> GetAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops
            .AsNoTracking()
            .Include(s => s.Theme)
            .FirstOrDefaultAsync(s => s.Id == shopId, cancellationToken);

        if (shop is null)
        {
            return null;
        }

        var branding = ShopSiteModelBuilder.ParseBranding(shop.BrandingJson);
        var manifest = await _themeManifest.LoadAsync(shop.Theme.ThemeKey, shop.Theme.PreviewImageUrl);

        return new ShopBrandingDto(
            shop.Id,
            shop.ThemeId,
            shop.Theme.ThemeKey,
            manifest.Colors,
            manifest.Fonts,
            branding.Colors,
            branding.Fonts,
            branding.LogoPlacement,
            branding.BannerPlacement,
            branding.CustomCss,
            branding.PageLayouts,
            manifest.Layouts);
    }

    public async Task<ShopBrandingDto?> UpdateAsync(
        Guid shopId,
        UpdateShopBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops
            .Include(s => s.Theme)
            .FirstOrDefaultAsync(s => s.Id == shopId, cancellationToken);

        if (shop is null)
        {
            return null;
        }

        var branding = new ShopBrandingModel
        {
            Colors = request.Colors ?? new Dictionary<string, string>(),
            Fonts = request.Fonts ?? new Dictionary<string, string>(),
            LogoPlacement = request.LogoPlacement,
            BannerPlacement = request.BannerPlacement,
            CustomCss = _cssSanitizer.Sanitize(request.CustomCss),
            PageLayouts = request.PageLayouts ?? new Dictionary<string, string>()
        };

        if (request.ThemeId.HasValue && request.ThemeId.Value != shop.ThemeId)
        {
            var themeExists = await _db.Themes.AnyAsync(t => t.Id == request.ThemeId.Value && t.IsActive, cancellationToken);
            if (!themeExists)
            {
                throw new InvalidOperationException("Selected theme is not available.");
            }

            shop.ThemeId = request.ThemeId.Value;
            await _db.Entry(shop).Reference(s => s.Theme).LoadAsync(cancellationToken);
        }

        shop.BrandingJson = JsonSerializer.Serialize(branding, JsonOptions);
        shop.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return await GetAsync(shopId, cancellationToken);
    }
}
