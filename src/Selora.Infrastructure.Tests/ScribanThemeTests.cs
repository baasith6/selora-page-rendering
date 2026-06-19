using Selora.Core.Enums;
using Selora.Core.Models;
using Selora.Core.Models.SiteGeneration;
using Selora.Infrastructure.Services;
using Xunit;

namespace Selora.Infrastructure.Tests;

public class ScribanThemeTests
{
    [Theory]
    [InlineData("modern-retail", "hero-split")]
    [InlineData("minimal-shop", "hero-minimal")]
    [InlineData("premium-fashion", "hero-editorial")]
    public async Task HomeTemplate_RendersHtml(string themeKey, string layoutMarker)
    {
        var themesRoot = ResolveThemesRoot();
        var loader = new ThemeTemplateLoader(themesRoot, themeKey);
        var templatePath = Path.Combine(themesRoot, themeKey, "home.html");

        var model = CreateSampleModel(themeKey);
        var html = await ScribanRenderer.RenderAsync(templatePath, model, loader);

        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("Welcome to Test Shop", html);
        Assert.Contains(layoutMarker, html);
    }

    [Theory]
    [InlineData("modern-retail", "about-split")]
    [InlineData("minimal-shop", "about-editorial")]
    [InlineData("premium-fashion", "about-editorial")]
    public async Task AboutLayoutTemplate_RendersMarker(string themeKey, string layoutMarker)
    {
        var themesRoot = ResolveThemesRoot();
        var loader = new ThemeTemplateLoader(themesRoot, themeKey);
        var templatePath = Path.Combine(themesRoot, themeKey, $"{layoutMarker}.html");
        if (!File.Exists(templatePath))
        {
            templatePath = Path.Combine(themesRoot, themeKey, "about.html");
        }

        var model = CreateAboutModel(themeKey);
        var html = await ScribanRenderer.RenderAsync(templatePath, model, loader);

        Assert.Contains(layoutMarker, html);
        Assert.Contains("Our Story", html);
    }

    [Theory]
    [InlineData("premium-fashion", "contact-split")]
    [InlineData("modern-retail", "contact-info-map")]
    [InlineData("minimal-shop", "contact-centered")]
    public async Task ContactLayoutTemplate_RendersMarker(string themeKey, string layoutMarker)
    {
        var themesRoot = ResolveThemesRoot();
        var loader = new ThemeTemplateLoader(themesRoot, themeKey);
        var templatePath = Path.Combine(themesRoot, themeKey, $"{layoutMarker}.html");

        var model = CreateContactModel(themeKey);
        var html = await ScribanRenderer.RenderAsync(templatePath, model, loader);

        Assert.Contains(layoutMarker, html);
    }

    [Theory]
    [InlineData("modern-retail")]
    [InlineData("minimal-shop")]
    [InlineData("premium-fashion")]
    public async Task HomeTemplate_IncludesMobileNav(string themeKey)
    {
        var themesRoot = ResolveThemesRoot();
        var loader = new ThemeTemplateLoader(themesRoot, themeKey);
        var templatePath = Path.Combine(themesRoot, themeKey, "home.html");

        var model = CreateSampleModel(themeKey);
        var html = await ScribanRenderer.RenderAsync(templatePath, model, loader);

        Assert.Contains("nav-toggle", html);
        Assert.Contains("nav-open", html);
    }

    [Fact]
    public void AllSeededThemes_HaveTemplateFolders()
    {
        var themesRoot = ResolveThemesRoot();
        var expected = new[] { "modern-retail", "minimal-shop", "premium-fashion" };

        foreach (var themeKey in expected)
        {
            Assert.True(
                ThemeAvailability.IsThemeAvailable(themesRoot, themeKey),
                $"Theme '{themeKey}' should have home.html in {themesRoot}");
        }
    }

    [Fact]
    public void ShopSiteModelBuilder_GetOutputFile_MapsHomeToIndex()
    {
        Assert.Equal("index.html", ShopSiteModelBuilder.GetOutputFile(PageType.Home, "home"));
        Assert.Equal("about.html", ShopSiteModelBuilder.GetOutputFile(PageType.About, "about"));
    }

    private static ShopSiteModel CreateSampleModel(string themeKey) => new()
    {
        Shop = new ShopDetailsModel
        {
            Name = "Test Shop",
            Slug = "test-shop",
            Description = "A test shop",
            WhatsappNumberDigits = "94771234567"
        },
        Theme = new ThemeConfigModel
        {
            Name = themeKey,
            Key = themeKey,
            Colors = new Dictionary<string, string> { ["primary"] = "#2563eb" },
            Fonts = new Dictionary<string, string> { ["body"] = "sans-serif" }
        },
        Branding = new BrandingSiteModel(),
        Urls = new SiteUrlsModel
        {
            BaseUrl = "http://localhost:5253/preview/test-shop",
            CanonicalUrl = "http://localhost:5253/preview/test-shop/index.html",
            Year = 2026
        },
        Navigation =
        [
            new NavigationItemModel { Title = "Home", Slug = "home", Href = "index.html", IsActive = true },
            new NavigationItemModel { Title = "About", Slug = "about", Href = "about.html" }
        ],
        Products =
        [
            new ProductSiteModel
            {
                Name = "Sample Product",
                Price = 19.99m,
                PriceFormatted = "$19.99",
                IsAvailable = true,
                WhatsappUrl = "https://wa.me/94771234567"
            }
        ],
        Page = CreateHomePageModel()
    };

    private static PageSiteModel CreateHomePageModel() => new()
    {
        Title = "Home",
        Slug = "home",
        PageType = "home",
        MetaTitle = "Welcome",
        MetaDescription = "Welcome to Test Shop",
        Layout = "default",
        Blocks =
        [
            new ContentBlockSiteModel
            {
                Id = "hero",
                Type = BlockTypes.Hero,
                Order = 0,
                Props = new Dictionary<string, object?>
                {
                    ["title"] = "Welcome to Test Shop",
                    ["subtitle"] = "Quality products for everyone",
                    ["cta_text"] = "Contact Us"
                }
            },
            new ContentBlockSiteModel
            {
                Id = "grid",
                Type = BlockTypes.ProductGrid,
                Order = 1,
                Props = new Dictionary<string, object?> { ["limit"] = 6, ["show_view_all"] = true }
            }
        ],
        Content = new Dictionary<string, object?>()
    };

    private static ShopSiteModel CreateAboutModel(string themeKey)
    {
        var model = CreateSampleModel(themeKey);
        model.Page = new PageSiteModel
        {
            Title = "About",
            Slug = "about",
            PageType = "about",
            Layout = "split",
            Blocks =
            [
                new ContentBlockSiteModel
                {
                    Id = "intro",
                    Type = BlockTypes.Intro,
                    Order = 0,
                    Props = new Dictionary<string, object?> { ["headline"] = "About Us" }
                },
                new ContentBlockSiteModel
                {
                    Id = "story",
                    Type = BlockTypes.RichText,
                    Order = 1,
                    Props = new Dictionary<string, object?> { ["html"] = "<p>Our Story</p>" }
                }
            ],
            Content = new Dictionary<string, object?>()
        };
        return model;
    }

    private static ShopSiteModel CreateContactModel(string themeKey)
    {
        var model = CreateSampleModel(themeKey);
        model.Shop.GoogleMapsUrl = "https://maps.google.com/?q=Colombo";
        model.Page = new PageSiteModel
        {
            Title = "Contact",
            Slug = "contact",
            PageType = "contact",
            Layout = "info-map",
            Blocks =
            [
                new ContentBlockSiteModel
                {
                    Id = "intro",
                    Type = BlockTypes.Intro,
                    Order = 0,
                    Props = new Dictionary<string, object?> { ["text"] = "Reach out to us" }
                },
                new ContentBlockSiteModel
                {
                    Id = "info",
                    Type = BlockTypes.ContactInfo,
                    Order = 1,
                    Props = new Dictionary<string, object?> { ["title"] = "Get in Touch", ["show_whatsapp"] = true }
                },
                new ContentBlockSiteModel
                {
                    Id = "map",
                    Type = BlockTypes.MapEmbed,
                    Order = 2,
                    Props = new Dictionary<string, object?> { ["show_map"] = true }
                }
            ],
            Content = new Dictionary<string, object?>()
        };
        return model;
    }

    private static string ResolveThemesRoot()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8; i++)
        {
            var candidate = Path.GetFullPath(Path.Combine(dir, "themes"));
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.GetFullPath(Path.Combine(dir, "..", "..", "..", "..", "themes"));
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = Path.GetFullPath(Path.Combine(dir, ".."));
        }

        throw new DirectoryNotFoundException("Could not locate themes/ folder.");
    }
}
