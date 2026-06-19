using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Selora.Core.DTOs;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Core.Models;
using Selora.Core.Models.SiteGeneration;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class StaticSiteGeneratorService : IStaticSiteGenerator
{
    private readonly SeloraDbContext _db;
    private readonly ShopSiteModelBuilder _modelBuilder;
    private readonly SiteGeneratorSettings _settings;
    private readonly MediaStorageSettings _mediaSettings;
    private readonly R2StaticSiteStorage _r2Storage;
    private readonly ILogger<StaticSiteGeneratorService> _logger;

    public StaticSiteGeneratorService(
        SeloraDbContext db,
        ShopSiteModelBuilder modelBuilder,
        IOptions<SiteGeneratorSettings> settings,
        IOptions<MediaStorageSettings> mediaSettings,
        R2StaticSiteStorage r2Storage,
        ILogger<StaticSiteGeneratorService> logger)
    {
        _db = db;
        _modelBuilder = modelBuilder;
        _settings = settings.Value;
        _mediaSettings = mediaSettings.Value;
        _r2Storage = r2Storage;
        _logger = logger;
    }

    public async Task<SiteGenerationResult> GenerateAsync(
        Guid shopId,
        SiteGenerationOptions options,
        CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops
            .AsNoTracking()
            .Include(s => s.Theme)
            .Include(s => s.Pages)
            .Include(s => s.Products)
            .Include(s => s.MediaFiles)
            .FirstOrDefaultAsync(s => s.Id == shopId, cancellationToken);

        if (shop is null)
        {
            throw new InvalidOperationException("Shop not found.");
        }

        var previewBase = options.IsDraft
            ? _settings.PreviewDraftBaseUrl.TrimEnd('/')
            : _settings.PreviewBaseUrl.TrimEnd('/');

        var baseUrl = options.BaseUrl
            ?? (options.IsPreview
                ? $"{previewBase}/{shop.Slug}"
                : $"https://{shop.Slug}.{_settings.PlatformDomain}");

        var themesRoot = ResolveThemesRoot();
        var themeDir = Path.Combine(themesRoot, shop.Theme.ThemeKey);
        if (!Directory.Exists(themeDir))
        {
            throw new InvalidOperationException($"Theme '{shop.Theme.ThemeKey}' not found at {themeDir}.");
        }

        var outputDir = options.IsDraft
            ? Path.Combine(Path.GetFullPath(_settings.OutputPath), _settings.DraftOutputSubfolder, shop.Slug)
            : Path.Combine(Path.GetFullPath(_settings.OutputPath), shop.Slug);

        if (Directory.Exists(outputDir))
        {
            Directory.Delete(outputDir, recursive: true);
        }

        Directory.CreateDirectory(outputDir);
        Directory.CreateDirectory(Path.Combine(outputDir, "assets", "css"));
        Directory.CreateDirectory(Path.Combine(outputDir, "assets", "images"));

        var (baseModel, pages) = await _modelBuilder.BuildAsync(shop, baseUrl, cancellationToken);
        var loader = new ThemeTemplateLoader(themesRoot, shop.Theme.ThemeKey);
        var generatedFiles = new List<string>();
        var assetUrlMap = await CopyAssetsAsync(shop, themeDir, outputDir, cancellationToken);

        RewriteModelAssetUrls(baseModel, assetUrlMap);

        foreach (var (page, content) in pages)
        {
            var pageModel = _modelBuilder.ForPage(baseModel, page, content, baseUrl);
            RewritePageBlockAssets(pageModel, assetUrlMap);

            var templatePath = _modelBuilder.ResolveTemplatePath(shop.Theme.ThemeKey, page.PageType, content.Layout);
            if (!File.Exists(templatePath))
            {
                throw new InvalidOperationException(
                    $"Template not found for theme '{shop.Theme.ThemeKey}' page {page.PageType} layout '{content.Layout}'.");
            }

            var html = await ScribanRenderer.RenderAsync(templatePath, pageModel, loader);
            html = RewriteHtmlAssetUrls(html, assetUrlMap);

            if (options.IsDraft)
            {
                html = InjectDraftNoIndex(html);
            }

            var outputFile = ShopSiteModelBuilder.GetOutputFile(page.PageType, page.Slug);
            var outputPath = Path.Combine(outputDir, outputFile);
            await File.WriteAllTextAsync(outputPath, html, Encoding.UTF8, cancellationToken);
            generatedFiles.Add(outputFile);
            _logger.LogInformation("Generated {File} for shop {Slug}", outputFile, shop.Slug);
        }

        var sitemapPath = Path.Combine(outputDir, "sitemap.xml");
        await File.WriteAllTextAsync(sitemapPath, BuildSitemap(baseUrl, pages), cancellationToken);
        generatedFiles.Add("sitemap.xml");

        var robotsPath = Path.Combine(outputDir, "robots.txt");
        var robots = options.IsDraft ? "User-agent: *\nDisallow: /\n" : BuildRobots(baseUrl);
        await File.WriteAllTextAsync(robotsPath, robots, cancellationToken);
        generatedFiles.Add("robots.txt");

        var previewUrl = $"{previewBase}/{shop.Slug}/";

        if (options.Target == SiteOutputTarget.R2 && !options.IsDraft)
        {
            await UploadToR2Async(outputDir, shop.Slug, options.IsPreview, cancellationToken);
        }

        return new SiteGenerationResult(
            shop.Id,
            shop.Slug,
            outputDir,
            previewUrl,
            generatedFiles,
            DateTime.UtcNow);
    }

    private static string InjectDraftNoIndex(string html)
    {
        const string tag = "<meta name=\"robots\" content=\"noindex, nofollow\">";
        if (html.Contains("name=\"robots\"", StringComparison.OrdinalIgnoreCase))
        {
            return html;
        }

        return html.Replace("</head>", $"  {tag}\n</head>", StringComparison.OrdinalIgnoreCase);
    }

    private static void RewritePageBlockAssets(ShopSiteModel pageModel, Dictionary<string, string> map)
    {
        foreach (var block in pageModel.Page.Blocks)
        {
            if (block.Props.TryGetValue("imageUrl", out var imageUrl) && imageUrl is string url)
            {
                block.Props["imageUrl"] = RewriteUrl(url, map);
            }

            if (block.Props.TryGetValue("image_url", out var imageUrlSnake) && imageUrlSnake is string urlSnake)
            {
                block.Props["image_url"] = RewriteUrl(urlSnake, map);
            }
        }
    }

    private async Task<Dictionary<string, string>> CopyAssetsAsync(
        Core.Entities.Shop shop,
        string themeDir,
        string outputDir,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var themeAssetsDir = Path.Combine(themeDir, "assets");
        if (Directory.Exists(themeAssetsDir))
        {
            CopyDirectory(themeAssetsDir, Path.Combine(outputDir, "assets"), map, "assets");
        }

        var uploadRoot = Path.GetFullPath(_mediaSettings.UploadPath);
        foreach (var media in shop.MediaFiles)
        {
            var sourcePath = Path.Combine(uploadRoot, media.StoragePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sourcePath))
            {
                continue;
            }

            var destName = $"{media.Id:N}{Path.GetExtension(sourcePath)}";
            var relativeDest = $"assets/images/{destName}";
            var destPath = Path.Combine(outputDir, relativeDest.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(sourcePath, destPath, overwrite: true);

            var publicUrl = $"{_mediaSettings.PublicBaseUrl.TrimEnd('/')}/{media.StoragePath}";
            map[publicUrl] = relativeDest;
            map[media.StoragePath] = relativeDest;
            map[$"/uploads/{media.StoragePath}"] = relativeDest;

            if (!string.IsNullOrWhiteSpace(media.ThumbnailPath))
            {
                var thumbSource = Path.Combine(uploadRoot, media.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(thumbSource))
                {
                    var thumbDestName = $"{media.Id:N}_thumb{Path.GetExtension(thumbSource)}";
                    var thumbRelativeDest = $"assets/images/{thumbDestName}";
                    var thumbDestPath = Path.Combine(outputDir, thumbRelativeDest.Replace('/', Path.DirectorySeparatorChar));
                    File.Copy(thumbSource, thumbDestPath, overwrite: true);

                    var thumbPublicUrl = $"{_mediaSettings.PublicBaseUrl.TrimEnd('/')}/{media.ThumbnailPath}";
                    map[thumbPublicUrl] = thumbRelativeDest;
                    map[media.ThumbnailPath] = thumbRelativeDest;
                    map[$"/uploads/{media.ThumbnailPath}"] = thumbRelativeDest;
                }
            }
        }

        foreach (var product in shop.Products.Where(p => !string.IsNullOrWhiteSpace(p.ImageUrl)))
        {
            var url = product.ImageUrl!;
            if (map.ContainsKey(url))
            {
                continue;
            }

            var storagePath = ExtractStoragePath(url);
            if (storagePath is null)
            {
                continue;
            }

            var sourcePath = Path.Combine(uploadRoot, storagePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sourcePath))
            {
                continue;
            }

            var destName = $"product-{product.Id:N}{Path.GetExtension(sourcePath)}";
            var relativeDest = $"assets/images/{destName}";
            var destPath = Path.Combine(outputDir, relativeDest.Replace('/', Path.DirectorySeparatorChar));
            File.Copy(sourcePath, destPath, overwrite: true);
            map[url] = relativeDest;
        }

        await Task.CompletedTask;
        return map;
    }

    private static void RewriteModelAssetUrls(ShopSiteModel baseModel, Dictionary<string, string> map)
    {
        baseModel.Shop.LogoUrl = RewriteUrl(baseModel.Shop.LogoUrl, map);
        baseModel.Shop.BannerUrl = RewriteUrl(baseModel.Shop.BannerUrl, map);

        foreach (var product in baseModel.Products)
        {
            product.ImageUrl = RewriteUrl(product.ImageUrl, map);
        }

        foreach (var image in baseModel.Gallery)
        {
            image.Url = RewriteUrl(image.Url, map) ?? image.Url;
        }
    }

    private static string RewriteHtmlAssetUrls(string html, Dictionary<string, string> map)
    {
        foreach (var (from, to) in map.OrderByDescending(k => k.Key.Length))
        {
            html = html.Replace(from, to, StringComparison.OrdinalIgnoreCase);
        }

        return html;
    }

    private static string? RewriteUrl(string? url, Dictionary<string, string> map)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return url;
        }

        return map.TryGetValue(url, out var mapped) ? mapped : url;
    }

    private static string? ExtractStoragePath(string url)
    {
        const string marker = "/uploads/";
        var idx = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        return idx >= 0 ? url[(idx + marker.Length)..] : null;
    }

    private static void CopyDirectory(string source, string dest, Dictionary<string, string> map, string urlPrefix)
    {
        Directory.CreateDirectory(dest);
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file).Replace('\\', '/');
            var destFile = Path.Combine(dest, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
            File.Copy(file, destFile, overwrite: true);
            map[$"{urlPrefix}/{relative}"] = $"{urlPrefix}/{relative}";
        }
    }

    private static string BuildSitemap(string baseUrl, List<(Core.Entities.Page Page, PageContentEnvelope Content)> pages)
    {
        var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
        var urlset = new XElement(ns + "urlset");

        foreach (var (page, _) in pages)
        {
            var loc = page.PageType == PageType.Home
                ? $"{baseUrl.TrimEnd('/')}/"
                : $"{baseUrl.TrimEnd('/')}/{page.Slug}.html";

            urlset.Add(new XElement(ns + "url",
                new XElement(ns + "loc", loc),
                new XElement(ns + "changefreq", "weekly")));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), urlset).ToString();
    }

    private static string BuildRobots(string baseUrl) =>
        $"""
        User-agent: *
        Allow: /

        Sitemap: {baseUrl.TrimEnd('/')}/sitemap.xml
        """;

    private async Task UploadToR2Async(
        string outputDir,
        string shopSlug,
        bool isPreview,
        CancellationToken cancellationToken)
    {
        var prefix = isPreview ? $"previews/{shopSlug}/latest" : $"sites/{shopSlug}/current";
        await _r2Storage.UploadDirectoryAsync(outputDir, prefix, cancellationToken);
        _logger.LogInformation("Uploaded site for {Slug} to R2 prefix {Prefix}", shopSlug, prefix);
    }

    private string ResolveThemesRoot()
    {
        var path = _settings.ThemesPath;
        return Path.IsPathRooted(path) ? path : Path.GetFullPath(path);
    }
}
