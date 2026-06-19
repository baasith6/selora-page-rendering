using System.Text.Json;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;

namespace Selora.Infrastructure.Services;

public class ThemeTemplateLoader : ITemplateLoader
{
    private readonly string _themeDirectory;
    private readonly string _sharedDirectory;

    public ThemeTemplateLoader(string themesRoot, string themeKey)
    {
        _themeDirectory = Path.Combine(themesRoot, themeKey);
        _sharedDirectory = Path.Combine(themesRoot, "_shared");
    }

    public string GetPath(TemplateContext context, SourceSpan callerSpan, string templateName)
    {
        var normalized = templateName.Replace('\\', '/').TrimStart('/');
        if (normalized.StartsWith("_shared/", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(_sharedDirectory, normalized["_shared/".Length..]);
        }

        var themePath = Path.Combine(_themeDirectory, normalized);
        if (File.Exists(themePath))
        {
            return themePath;
        }

        var sharedPath = Path.Combine(_sharedDirectory, normalized);
        return File.Exists(sharedPath) ? sharedPath : themePath;
    }

    public string Load(TemplateContext context, SourceSpan callerSpan, string templatePath)
    {
        if (!File.Exists(templatePath))
        {
            throw new FileNotFoundException($"Template not found: {templatePath}");
        }

        return File.ReadAllText(templatePath);
    }

    public ValueTask<string> LoadAsync(TemplateContext context, SourceSpan callerSpan, string templatePath)
    {
        return ValueTask.FromResult(Load(context, callerSpan, templatePath));
    }
}

public static class ScribanRenderer
{
    public static async Task<string> RenderAsync(string templatePath, object model, ThemeTemplateLoader loader)
    {
        var templateText = await File.ReadAllTextAsync(templatePath);
        var template = Template.Parse(templateText, templatePath);
        if (template.HasErrors)
        {
            throw new InvalidOperationException(
                $"Template parse errors in {templatePath}: {string.Join(", ", template.Messages)}");
        }

        var context = new TemplateContext
        {
            TemplateLoader = loader,
            MemberRenamer = member => ConvertToSnakeCase(member.Name)
        };

        var scriptObject = new ScriptObject();
        scriptObject.Import(model, renamer: member => ConvertToSnakeCase(member.Name));
        scriptObject.Import(typeof(ScribanTemplateHelpers));
        context.PushGlobal(scriptObject);

        return await template.RenderAsync(context);
    }

    private static string ConvertToSnakeCase(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.Concat(name.Select((ch, i) =>
            i > 0 && char.IsUpper(ch) ? "_" + char.ToLowerInvariant(ch) : char.ToLowerInvariant(ch).ToString()));
    }
}

internal static class ScribanTemplateHelpers
{
    public static string Json(object? value) =>
        value is null ? "null" : JsonSerializer.Serialize(value);

    public static string Map_embed_url(string? googleMapsUrl)
    {
        if (string.IsNullOrWhiteSpace(googleMapsUrl))
        {
            return string.Empty;
        }

        if (googleMapsUrl.Contains("/embed", StringComparison.OrdinalIgnoreCase))
        {
            return googleMapsUrl;
        }

        if (googleMapsUrl.Contains("google.com/maps", StringComparison.OrdinalIgnoreCase))
        {
            return googleMapsUrl.Replace("/maps/", "/maps/embed/", StringComparison.OrdinalIgnoreCase)
                   .Replace("maps?", "maps/embed?", StringComparison.OrdinalIgnoreCase);
        }

        return $"https://maps.google.com/maps?q={Uri.EscapeDataString(googleMapsUrl)}&output=embed";
    }

    public static string Raw_html(string? html) => html ?? string.Empty;
}
