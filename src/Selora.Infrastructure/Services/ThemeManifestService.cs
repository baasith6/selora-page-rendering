using System.Text.Json;
using Microsoft.Extensions.Options;
using Selora.Core.Models;
using Selora.Infrastructure.Configuration;

namespace Selora.Infrastructure.Services;

public class ThemeManifestService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SiteGeneratorSettings _settings;

    public ThemeManifestService(IOptions<SiteGeneratorSettings> settings)
    {
        _settings = settings.Value;
    }

    public async Task<ThemeManifestModel> LoadAsync(string themeKey, string? previewImageUrl = null)
    {
        var themesRoot = ThemeAvailability.ResolveThemesRoot(_settings);
        var themeJsonPath = Path.Combine(themesRoot, themeKey, "theme.json");
        if (!File.Exists(themeJsonPath))
        {
            return new ThemeManifestModel { Key = themeKey, Name = themeKey, PreviewImageUrl = previewImageUrl };
        }

        await using var stream = File.OpenRead(themeJsonPath);
        var doc = await JsonSerializer.DeserializeAsync<ThemeJsonFile>(stream, JsonOptions)
                  ?? new ThemeJsonFile();

        return new ThemeManifestModel
        {
            Name = doc.Name ?? themeKey,
            Key = themeKey,
            Version = doc.Version ?? "1.0",
            Colors = doc.Colors ?? new Dictionary<string, string>(),
            Fonts = doc.Fonts ?? new Dictionary<string, string>(),
            Layouts = doc.Layouts ?? new Dictionary<string, List<ThemeLayoutOption>>(),
            PreviewImageUrl = previewImageUrl ?? $"/themes/{themeKey}/preview.svg"
        };
    }

    public string? GetDefaultLayout(string themeKey, string pageTypeKey)
    {
        var themesRoot = ThemeAvailability.ResolveThemesRoot(_settings);
        var themeJsonPath = Path.Combine(themesRoot, themeKey, "theme.json");
        if (!File.Exists(themeJsonPath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(themeJsonPath);
            var doc = JsonSerializer.Deserialize<ThemeJsonFile>(json, JsonOptions);
            if (doc?.Layouts is null || !doc.Layouts.TryGetValue(pageTypeKey, out var layouts))
            {
                return null;
            }

            return layouts.FirstOrDefault(l => l.Default)?.Key ?? layouts.FirstOrDefault()?.Key;
        }
        catch
        {
            return null;
        }
    }

    private sealed class ThemeJsonFile
    {
        public string? Name { get; set; }
        public string? Version { get; set; }
        public Dictionary<string, string>? Colors { get; set; }
        public Dictionary<string, string>? Fonts { get; set; }
        public Dictionary<string, List<ThemeLayoutOption>>? Layouts { get; set; }
    }
}
