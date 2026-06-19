using Selora.Core.Models;

namespace Selora.Core.Models.SiteGeneration;

/// <summary>
/// Root model passed to Scriban theme templates. Every theme must consume this contract.
/// </summary>
public class ShopSiteModel
{
    public ShopDetailsModel Shop { get; set; } = new();
    public ThemeConfigModel Theme { get; set; } = new();
    public BrandingSiteModel Branding { get; set; } = new();
    public SiteUrlsModel Urls { get; set; } = new();
    public List<NavigationItemModel> Navigation { get; set; } = [];
    public List<ProductSiteModel> Products { get; set; } = [];
    public List<GalleryImageModel> Gallery { get; set; } = [];
    public PageSiteModel Page { get; set; } = new();
    public PlatformSiteModel Platform { get; set; } = new();
    public List<string> ProductCategories { get; set; } = [];
}

public class PlatformSiteModel
{
    public string? AnalyticsScriptUrl { get; set; }
}

public class ShopDetailsModel
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string? BannerUrl { get; set; }
    public string? Phone { get; set; }
    public string? WhatsappNumber { get; set; }
    public string? WhatsappNumberDigits { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TikTokUrl { get; set; }
    public string? WhatsappTemplate { get; set; }
    public List<OpeningHoursEntry> OpeningHours { get; set; } = [];
}

public class ThemeConfigModel
{
    public string Name { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0";
    public Dictionary<string, string> Colors { get; set; } = new();
    public Dictionary<string, string> Fonts { get; set; } = new();
}

public class BrandingSiteModel
{
    public string LogoPlacement { get; set; } = "nav";
    public string BannerPlacement { get; set; } = "hero";
    public string CustomCss { get; set; } = string.Empty;
    public Dictionary<string, string> PageLayouts { get; set; } = new();
}

public class SiteUrlsModel
{
    public string BaseUrl { get; set; } = string.Empty;
    public string CanonicalUrl { get; set; } = string.Empty;
    public string PlatformDomain { get; set; } = string.Empty;
    public string LiveUrl { get; set; } = string.Empty;
    public string PreviewUrl { get; set; } = string.Empty;
    public int Year { get; set; } = DateTime.UtcNow.Year;
}

public class NavigationItemModel
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Href { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public NavigationItemModel Clone(bool isActive) => new()
    {
        Title = Title,
        Slug = Slug,
        Href = Href,
        IsActive = isActive
    };
}

public class ProductSiteModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string PriceFormatted { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; }
    public string WhatsappUrl { get; set; } = string.Empty;
}

public class GalleryImageModel
{
    public string Url { get; set; } = string.Empty;
    public string? AltText { get; set; }
}

public class PageSiteModel
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string PageType { get; set; } = string.Empty;
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string OutputFile { get; set; } = string.Empty;
    public string Layout { get; set; } = string.Empty;
    public List<ContentBlockSiteModel> Blocks { get; set; } = [];
    public object Content { get; set; } = new object();
}

public class ContentBlockSiteModel
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Order { get; set; }
    public Dictionary<string, object?> Props { get; set; } = new();
}
