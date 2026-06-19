using System.Text.Json;
using System.Text.Json.Serialization;

namespace Selora.Core.Models;

public static class BlockTypes
{
    public const string Hero = "hero";
    public const string Intro = "intro";
    public const string RichText = "rich_text";
    public const string Highlights = "highlights";
    public const string Cta = "cta";
    public const string ProductGrid = "product_grid";
    public const string GalleryGrid = "gallery_grid";
    public const string ContactInfo = "contact_info";
    public const string MapEmbed = "map_embed";
    public const string OpeningHours = "opening_hours";
    public const string Image = "image";
}

public class PageContentEnvelope
{
    public int Version { get; set; } = 2;
    public string Layout { get; set; } = string.Empty;
    public List<ContentBlock> Blocks { get; set; } = [];
}

public class ContentBlock
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Type { get; set; } = string.Empty;
    public int Order { get; set; }
    public JsonElement Props { get; set; }
}

public class HeroBlockProps
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string CtaText { get; set; } = "Contact Us";
    public string? CtaLink { get; set; }
}

public class IntroBlockProps
{
    public string Headline { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}

public class RichTextBlockProps
{
    public string Html { get; set; } = string.Empty;
}

public class HighlightsBlockProps
{
    public string Title { get; set; } = "Why Choose Us";
    public List<string> Items { get; set; } = [];
}

public class CtaBlockProps
{
    public string Text { get; set; } = string.Empty;
    public string? Link { get; set; }
    public string Style { get; set; } = "primary";
}

public class ProductGridBlockProps
{
    public string Title { get; set; } = string.Empty;
    public int Limit { get; set; } = 6;
    public bool ShowViewAll { get; set; } = true;
}

public class GalleryGridBlockProps
{
    public string Title { get; set; } = string.Empty;
}

public class ContactInfoBlockProps
{
    public string Title { get; set; } = "Get in Touch";
    public bool ShowWhatsapp { get; set; } = true;
}

public class MapEmbedBlockProps
{
    public bool ShowMap { get; set; } = true;
}

public class OpeningHoursBlockProps
{
    public string Title { get; set; } = "Opening Hours";
}

public class ImageBlockProps
{
    public string? ImageUrl { get; set; }
    public string Alt { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
}

public class BlockTypeDefinition
{
    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public IReadOnlyList<BlockFieldDefinition> Fields { get; set; } = [];
}

public class BlockFieldDefinition
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string FieldType { get; set; } = "text";
    public bool Required { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LogoPlacement
{
    Nav,
    Hero,
    Both
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BannerPlacement
{
    Hero,
    PageHeader,
    None
}
