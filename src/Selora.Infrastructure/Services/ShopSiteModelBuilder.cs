using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Selora.Core.Constants;
using Selora.Core.Enums;
using Selora.Core.Models;
using Selora.Core.Models.SiteGeneration;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class ShopSiteModelBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SeloraDbContext _db;
    private readonly SiteGeneratorSettings _settings;
    private readonly MediaStorageSettings _mediaSettings;
    private readonly ThemeManifestService _themeManifest;

    public ShopSiteModelBuilder(
        SeloraDbContext db,
        IOptions<SiteGeneratorSettings> settings,
        IOptions<MediaStorageSettings> mediaSettings,
        ThemeManifestService themeManifest)
    {
        _db = db;
        _settings = settings.Value;
        _mediaSettings = mediaSettings.Value;
        _themeManifest = themeManifest;
    }

    public async Task<(ShopSiteModel BaseModel, List<(Core.Entities.Page Page, PageContentEnvelope Content)> Pages)> BuildAsync(
        Core.Entities.Shop shop,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        var branding = ParseBranding(shop.BrandingJson);
        var themeConfig = await LoadThemeConfigAsync(shop.Theme.ThemeKey, branding);
        var openingHours = ParseOpeningHours(shop.OpeningHoursJson);
        var platformSettings = await _db.PlatformSettings.AsNoTracking()
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);
        var categories = await _db.ProductCategories.AsNoTracking()
            .Where(c => c.ShopId == shop.Id)
            .OrderBy(c => c.SortOrder)
            .Select(c => c.Name)
            .ToListAsync(cancellationToken);

        var mediaByUrl = shop.MediaFiles.ToDictionary(
            m => $"{_mediaSettings.PublicBaseUrl.TrimEnd('/')}/{m.StoragePath}",
            m => m,
            StringComparer.OrdinalIgnoreCase);

        var model = new ShopSiteModel
        {
            Shop = new ShopDetailsModel
            {
                Name = shop.ShopName,
                Slug = shop.Slug,
                Description = shop.Description,
                LogoUrl = shop.LogoUrl,
                BannerUrl = shop.BannerImageUrl,
                Phone = shop.Phone,
                WhatsappNumber = shop.WhatsappNumber,
                WhatsappNumberDigits = NormalizeWhatsappNumber(shop.WhatsappNumber ?? shop.Phone),
                Email = shop.Email,
                Address = shop.Address,
                GoogleMapsUrl = shop.GoogleMapsUrl,
                FacebookUrl = shop.FacebookUrl,
                InstagramUrl = shop.InstagramUrl,
                TikTokUrl = shop.TikTokUrl,
                WhatsappTemplate = shop.WhatsappMessageTemplate,
                OpeningHours = openingHours
            },
            Theme = themeConfig,
            Branding = new BrandingSiteModel
            {
                LogoPlacement = branding.LogoPlacement.ToString().ToLowerInvariant(),
                BannerPlacement = branding.BannerPlacement.ToString().ToLowerInvariant(),
                CustomCss = branding.CustomCss,
                PageLayouts = branding.PageLayouts
            },
            Urls = new SiteUrlsModel
            {
                BaseUrl = baseUrl.TrimEnd('/'),
                PlatformDomain = _settings.PlatformDomain,
                LiveUrl = $"https://{shop.Slug}.{_settings.PlatformDomain}",
                PreviewUrl = $"{_settings.PreviewBaseUrl.TrimEnd('/')}/{shop.Slug}/",
                Year = DateTime.UtcNow.Year
            },
            Platform = new PlatformSiteModel
            {
                AnalyticsScriptUrl = platformSettings.GetValueOrDefault(PlatformSettingKeys.AnalyticsScriptUrl)
            },
            ProductCategories = categories,
            Navigation = shop.Pages
                .Where(p => p.IsActive)
                .OrderBy(p => p.SortOrder)
                .Select(p => new NavigationItemModel
                {
                    Title = p.Title,
                    Slug = p.Slug,
                    Href = GetPageHref(p.PageType, p.Slug)
                })
                .ToList(),
            Products = shop.Products
                .OrderBy(p => p.SortOrder)
                .ThenBy(p => p.Name)
                .Select(p => MapProduct(p, shop, mediaByUrl))
                .ToList(),
            Gallery = shop.MediaFiles
                .Where(m => m.UsageType == MediaUsageType.Gallery)
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new GalleryImageModel
                {
                    Url = ResolveMediaUrl(m, preferThumbnail: true),
                    AltText = m.AltText
                })
                .ToList()
        };

        var pages = shop.Pages
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .Select(p =>
            {
                var envelope = PageContentHelper.DeserializeEnvelope(p.PageType, p.ContentJson);
                envelope.Layout = ResolveLayout(p.PageType, envelope, branding, shop.Theme.ThemeKey);
                return (p, envelope);
            })
            .ToList();

        return (model, pages);
    }

    public ShopSiteModel ForPage(ShopSiteModel baseModel, Core.Entities.Page page, PageContentEnvelope content, string baseUrl)
    {
        var clone = CloneBase(baseModel);
        clone.Urls = new SiteUrlsModel
        {
            BaseUrl = baseModel.Urls.BaseUrl,
            CanonicalUrl = $"{baseUrl.TrimEnd('/')}/{GetPageHref(page.PageType, page.Slug)}",
            PlatformDomain = baseModel.Urls.PlatformDomain,
            LiveUrl = baseModel.Urls.LiveUrl,
            PreviewUrl = baseModel.Urls.PreviewUrl,
            Year = baseModel.Urls.Year
        };
        clone.Navigation = baseModel.Navigation
            .Select(n => n.Clone(string.Equals(n.Slug, page.Slug, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        clone.Page = new PageSiteModel
        {
            Title = page.Title,
            Slug = page.Slug,
            PageType = page.PageType.ToString().ToLowerInvariant(),
            MetaTitle = page.MetaTitle ?? page.Title,
            MetaDescription = page.MetaDescription ?? baseModel.Shop.Description,
            OutputFile = GetOutputFile(page.PageType, page.Slug),
            Layout = content.Layout,
            Blocks = MapBlocks(content),
            Content = BuildLegacyContent(content)
        };
        return clone;
    }

    public static string GetOutputFile(PageType pageType, string slug) =>
        pageType == PageType.Home ? "index.html" : $"{slug}.html";

    public static string GetPageHref(PageType pageType, string slug) =>
        pageType == PageType.Home ? "index.html" : $"{slug}.html";

    public static string GetTemplateName(PageType pageType, string? layout = null) =>
        pageType switch
        {
            PageType.Home => "home.html",
            PageType.About when !string.IsNullOrWhiteSpace(layout) => $"about-{layout}.html",
            PageType.Contact when !string.IsNullOrWhiteSpace(layout) => $"contact-{layout}.html",
            PageType.About => "about.html",
            PageType.Products => "products.html",
            PageType.Gallery => "gallery.html",
            PageType.Contact => "contact.html",
            _ => "page.html"
        };

    public string ResolveTemplatePath(string themeKey, PageType pageType, string layout)
    {
        var themesRoot = ResolveThemesRoot();
        var candidates = new List<string>();

        if (!string.IsNullOrWhiteSpace(layout))
        {
            candidates.Add(GetTemplateName(pageType, layout));
        }

        candidates.Add(GetTemplateName(pageType));

        foreach (var name in candidates.Distinct())
        {
            var themePath = Path.Combine(themesRoot, themeKey, name);
            if (File.Exists(themePath))
            {
                return themePath;
            }
        }

        return Path.Combine(themesRoot, themeKey, GetTemplateName(pageType));
    }

    public string ResolveLayout(PageType pageType, PageContentEnvelope envelope, ShopBrandingModel branding, string themeKey)
    {
        if (!string.IsNullOrWhiteSpace(envelope.Layout))
        {
            return envelope.Layout;
        }

        var pageTypeKey = pageType.ToString().ToLowerInvariant();
        if (branding.PageLayouts.TryGetValue(pageTypeKey, out var brandingLayout) &&
            !string.IsNullOrWhiteSpace(brandingLayout))
        {
            return brandingLayout;
        }

        return _themeManifest.GetDefaultLayout(themeKey, pageTypeKey)
               ?? BlockRegistryService.GetDefaultLayout(pageType);
    }

    public static ShopBrandingModel ParseBranding(string? brandingJson)
    {
        if (string.IsNullOrWhiteSpace(brandingJson) || brandingJson == "{}")
        {
            return new ShopBrandingModel();
        }

        try
        {
            return JsonSerializer.Deserialize<ShopBrandingModel>(brandingJson, JsonOptions) ?? new ShopBrandingModel();
        }
        catch
        {
            return new ShopBrandingModel();
        }
    }

    private static List<ContentBlockSiteModel> MapBlocks(PageContentEnvelope envelope) =>
        envelope.Blocks
            .OrderBy(b => b.Order)
            .Select(block =>
            {
                var props = JsonElementToDictionary(block.Props);
                return new ContentBlockSiteModel
                {
                    Id = block.Id,
                    Type = block.Type,
                    Order = block.Order,
                    Props = props.ToDictionary(
                        kvp => ToSnakeCase(kvp.Key),
                        kvp => kvp.Value)
                };
            })
            .ToList();

    private static string ToSnakeCase(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.Concat(name.Select((ch, i) =>
            i > 0 && char.IsUpper(ch) ? "_" + char.ToLowerInvariant(ch) : char.ToLowerInvariant(ch).ToString()));
    }

    private static Dictionary<string, object?> JsonElementToDictionary(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return new Dictionary<string, object?>();
        }

        var dict = new Dictionary<string, object?>();
        foreach (var prop in element.EnumerateObject())
        {
            dict[prop.Name] = JsonElementToObject(prop.Value);
        }

        return dict;
    }

    private static object? JsonElementToObject(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number when element.TryGetInt32(out var i) => i,
        JsonValueKind.Number => element.GetDecimal(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Array => element.EnumerateArray().Select(JsonElementToObject).ToList(),
        JsonValueKind.Object => JsonElementToDictionary(element),
        _ => null
    };

    private static object BuildLegacyContent(PageContentEnvelope envelope)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var block in envelope.Blocks.OrderBy(b => b.Order))
        {
            switch (block.Type)
            {
                case BlockTypes.Hero:
                    var hero = block.Props.Deserialize<HeroBlockProps>(JsonOptions);
                    if (hero is not null)
                    {
                        dict["hero_title"] = hero.Title;
                        dict["hero_subtitle"] = hero.Subtitle;
                        dict["hero_image_url"] = hero.ImageUrl;
                        dict["cta_text"] = hero.CtaText;
                        dict["cta_link"] = hero.CtaLink;
                    }

                    break;
                case BlockTypes.Intro:
                    var intro = block.Props.Deserialize<IntroBlockProps>(JsonOptions);
                    if (intro is not null)
                    {
                        dict["headline"] = intro.Headline;
                        dict["intro_text"] = intro.Text;
                    }

                    break;
                case BlockTypes.RichText:
                    var rich = block.Props.Deserialize<RichTextBlockProps>(JsonOptions);
                    if (rich is not null)
                    {
                        dict["story_html"] = rich.Html;
                    }

                    break;
                case BlockTypes.Highlights:
                    var highlights = block.Props.Deserialize<HighlightsBlockProps>(JsonOptions);
                    if (highlights is not null)
                    {
                        dict["highlights"] = highlights.Items;
                    }

                    break;
                case BlockTypes.MapEmbed:
                    var map = block.Props.Deserialize<MapEmbedBlockProps>(JsonOptions);
                    if (map is not null)
                    {
                        dict["show_map"] = map.ShowMap;
                    }

                    break;
            }
        }

        return dict;
    }

    private ProductSiteModel MapProduct(
        Core.Entities.Product product,
        Core.Entities.Shop shop,
        Dictionary<string, Core.Entities.MediaFile> mediaByUrl)
    {
        var template = product.WhatsappMessageTemplate ?? shop.WhatsappMessageTemplate
            ?? "Hi, I'm interested in {productName} priced at {price}.";

        var message = template
            .Replace("{productName}", product.Name, StringComparison.OrdinalIgnoreCase)
            .Replace("{price}", product.Price.ToString("C", CultureInfo.CurrentCulture), StringComparison.OrdinalIgnoreCase);

        var whatsappNumber = NormalizeWhatsappNumber(shop.WhatsappNumber ?? shop.Phone);
        var whatsappUrl = whatsappNumber is null
            ? string.Empty
            : $"https://wa.me/{whatsappNumber}?text={Uri.EscapeDataString(message)}";

        return new ProductSiteModel
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Price = product.Price,
            PriceFormatted = product.Price.ToString("C", CultureInfo.CurrentCulture),
            Description = product.Description,
            Category = product.Category,
            ImageUrl = ResolveProductImageUrl(product.ImageUrl, mediaByUrl),
            IsAvailable = product.IsAvailable,
            WhatsappUrl = whatsappUrl
        };
    }

    private string? ResolveProductImageUrl(
        string? imageUrl,
        Dictionary<string, Core.Entities.MediaFile> mediaByUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return imageUrl;
        }

        if (mediaByUrl.TryGetValue(imageUrl, out var media))
        {
            return ResolveMediaUrl(media, preferThumbnail: true);
        }

        return imageUrl;
    }

    private string ResolveMediaUrl(Core.Entities.MediaFile media, bool preferThumbnail)
    {
        var baseUrl = _mediaSettings.PublicBaseUrl.TrimEnd('/');
        if (preferThumbnail && !string.IsNullOrWhiteSpace(media.ThumbnailPath))
        {
            return $"{baseUrl}/{media.ThumbnailPath}";
        }

        return $"{baseUrl}/{media.StoragePath}";
    }

    private static string? NormalizeWhatsappNumber(string? number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return null;
        }

        var digits = Regex.Replace(number, @"[^\d]", string.Empty);
        return string.IsNullOrEmpty(digits) ? null : digits;
    }

    private static List<OpeningHoursEntry> ParseOpeningHours(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return OpeningHoursDefaults.CreateDefault();
        }

        try
        {
            return JsonSerializer.Deserialize<List<OpeningHoursEntry>>(json, JsonOptions)
                   ?? OpeningHoursDefaults.CreateDefault();
        }
        catch
        {
            return OpeningHoursDefaults.CreateDefault();
        }
    }

    private async Task<ThemeConfigModel> LoadThemeConfigAsync(string themeKey, ShopBrandingModel branding)
    {
        var manifest = await _themeManifest.LoadAsync(themeKey);
        var colors = new Dictionary<string, string>(manifest.Colors);
        foreach (var (key, value) in branding.Colors)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                colors[key] = value;
            }
        }

        var fonts = new Dictionary<string, string>(manifest.Fonts);
        foreach (var (key, value) in branding.Fonts)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                fonts[key] = value;
            }
        }

        return new ThemeConfigModel
        {
            Name = manifest.Name,
            Key = themeKey,
            Version = manifest.Version,
            Colors = colors,
            Fonts = fonts
        };
    }

    private string ResolveThemesRoot()
    {
        var path = _settings.ThemesPath;
        return Path.IsPathRooted(path) ? path : Path.GetFullPath(path);
    }

    private static ShopSiteModel CloneBase(ShopSiteModel source) => new()
    {
        Shop = source.Shop,
        Theme = source.Theme,
        Branding = source.Branding,
        Urls = new SiteUrlsModel
        {
            BaseUrl = source.Urls.BaseUrl,
            CanonicalUrl = source.Urls.CanonicalUrl,
            PlatformDomain = source.Urls.PlatformDomain,
            LiveUrl = source.Urls.LiveUrl,
            PreviewUrl = source.Urls.PreviewUrl,
            Year = source.Urls.Year
        },
        Navigation = source.Navigation.Select(n => n.Clone(n.IsActive)).ToList(),
        Products = source.Products,
        Gallery = source.Gallery,
        Platform = source.Platform,
        ProductCategories = source.ProductCategories
    };
}
