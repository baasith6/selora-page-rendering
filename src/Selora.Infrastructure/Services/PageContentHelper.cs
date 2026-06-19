using System.Text.Json;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Core.Models;

namespace Selora.Infrastructure.Services;

public static class PageContentHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static PageContentEnvelope DeserializeEnvelope(PageType pageType, string contentJson) =>
        PageContentMigrator.MigrateToV2(pageType, contentJson);

    public static object Deserialize(PageType pageType, string contentJson) =>
        DeserializeEnvelope(pageType, contentJson);

    public static string Serialize(PageType pageType, object content, BlockRegistryService? registry = null)
    {
        var envelope = NormalizeInput(pageType, content, registry);
        return JsonSerializer.Serialize(envelope, JsonOptions);
    }

    public static PageContentEnvelope SanitizeContent(
        PageType pageType,
        PageContentEnvelope envelope,
        IHtmlSanitizerService sanitizer,
        BlockRegistryService registry)
    {
        foreach (var block in envelope.Blocks)
        {
            if (block.Type == BlockTypes.RichText)
            {
                var props = block.Props.Deserialize<RichTextBlockProps>(JsonOptions) ?? new RichTextBlockProps();
                props.Html = sanitizer.Sanitize(props.Html);
                block.Props = JsonSerializer.SerializeToElement(props, JsonOptions);
            }
        }

        return registry.Normalize(pageType, envelope);
    }

    public static object SanitizeContent(PageType pageType, object content, IHtmlSanitizerService sanitizer)
    {
        var registry = new BlockRegistryService();
        var envelope = NormalizeInput(pageType, content, registry);
        return SanitizeContent(pageType, envelope, sanitizer, registry);
    }

    private static PageContentEnvelope NormalizeInput(PageType pageType, object content, BlockRegistryService? registry)
    {
        registry ??= new BlockRegistryService();

        PageContentEnvelope envelope;
        switch (content)
        {
            case PageContentEnvelope existing:
                envelope = existing;
                break;
            case JsonElement el when el.ValueKind == JsonValueKind.Object:
                envelope = el.TryGetProperty("version", out _) || el.TryGetProperty("blocks", out _)
                    ? el.Deserialize<PageContentEnvelope>(JsonOptions) ?? PageContentMigrator.CreateDefault(pageType)
                    : PageContentMigrator.MigrateToV2(pageType, el.GetRawText());
                break;
            default:
                envelope = PageContentMigrator.MigrateToV2(
                    pageType,
                    JsonSerializer.Serialize(content, JsonOptions));
                break;
        }

        return registry.Normalize(pageType, envelope);
    }
}
