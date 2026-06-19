using System.Text.Json;
using System.Text.RegularExpressions;
using Selora.Core.Enums;
using Selora.Core.Models;

namespace Selora.Infrastructure.Services;

public class BlockRegistryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly Dictionary<PageType, string[]> AllowedBlocks = new()
    {
        [PageType.Home] = [BlockTypes.Hero, BlockTypes.ProductGrid, BlockTypes.Cta, BlockTypes.RichText],
        [PageType.About] = [BlockTypes.Intro, BlockTypes.RichText, BlockTypes.Highlights, BlockTypes.Image],
        [PageType.Products] = [BlockTypes.Intro, BlockTypes.ProductGrid],
        [PageType.Gallery] = [BlockTypes.Intro, BlockTypes.GalleryGrid],
        [PageType.Contact] = [BlockTypes.Intro, BlockTypes.ContactInfo, BlockTypes.MapEmbed, BlockTypes.OpeningHours]
    };

    private static readonly Dictionary<string, BlockTypeDefinition> Definitions = BuildDefinitions();

    public IReadOnlyDictionary<PageType, string[]> GetAllowedBlocks() => AllowedBlocks;

    public IReadOnlyList<BlockTypeDefinition> GetDefinitionsForPage(PageType pageType)
    {
        if (!AllowedBlocks.TryGetValue(pageType, out var types))
        {
            return [];
        }

        return types.Select(t => Definitions[t]).ToList();
    }

    public IReadOnlyDictionary<string, BlockTypeDefinition> GetAllDefinitions() => Definitions;

    public void Validate(PageType pageType, PageContentEnvelope envelope)
    {
        if (envelope.Version < 2)
        {
            throw new InvalidOperationException("Page content must be version 2.");
        }

        var allowed = AllowedBlocks.GetValueOrDefault(pageType) ?? [];
        foreach (var block in envelope.Blocks)
        {
            if (!allowed.Contains(block.Type))
            {
                throw new InvalidOperationException($"Block type '{block.Type}' is not allowed on {pageType} pages.");
            }

            ValidateBlockProps(block);
        }
    }

    public PageContentEnvelope Normalize(PageType pageType, PageContentEnvelope envelope)
    {
        envelope.Version = 2;
        if (string.IsNullOrWhiteSpace(envelope.Layout))
        {
            envelope.Layout = GetDefaultLayout(pageType);
        }

        envelope.Blocks = envelope.Blocks
            .OrderBy(b => b.Order)
            .Select((block, index) =>
            {
                block.Order = index;
                if (string.IsNullOrWhiteSpace(block.Id))
                {
                    block.Id = Guid.NewGuid().ToString("N");
                }

                return block;
            })
            .ToList();

        Validate(pageType, envelope);
        return envelope;
    }

    public static string GetDefaultLayout(PageType pageType) => pageType switch
    {
        PageType.About => "split",
        PageType.Contact => "info-map",
        _ => "default"
    };

    private static void ValidateBlockProps(ContentBlock block)
    {
        switch (block.Type)
        {
            case BlockTypes.Hero:
                ValidateProps<HeroBlockProps>(block);
                break;
            case BlockTypes.Intro:
                ValidateProps<IntroBlockProps>(block);
                break;
            case BlockTypes.RichText:
                var rich = DeserializeProps<RichTextBlockProps>(block);
                if (rich.Html.Length > 50_000)
                {
                    throw new InvalidOperationException("Rich text content exceeds maximum length.");
                }

                break;
            case BlockTypes.Highlights:
                ValidateProps<HighlightsBlockProps>(block);
                break;
            case BlockTypes.Cta:
                ValidateProps<CtaBlockProps>(block);
                break;
            case BlockTypes.ProductGrid:
                ValidateProps<ProductGridBlockProps>(block);
                break;
            case BlockTypes.GalleryGrid:
                ValidateProps<GalleryGridBlockProps>(block);
                break;
            case BlockTypes.ContactInfo:
                ValidateProps<ContactInfoBlockProps>(block);
                break;
            case BlockTypes.MapEmbed:
                ValidateProps<MapEmbedBlockProps>(block);
                break;
            case BlockTypes.OpeningHours:
                ValidateProps<OpeningHoursBlockProps>(block);
                break;
            case BlockTypes.Image:
                ValidateProps<ImageBlockProps>(block);
                break;
            default:
                throw new InvalidOperationException($"Unknown block type '{block.Type}'.");
        }
    }

    private static void ValidateProps<T>(ContentBlock block) where T : class, new()
    {
        _ = DeserializeProps<T>(block);
    }

    private static T DeserializeProps<T>(ContentBlock block) where T : class, new()
    {
        try
        {
            return block.Props.Deserialize<T>(JsonOptions) ?? new T();
        }
        catch
        {
            throw new InvalidOperationException($"Invalid props for block type '{block.Type}'.");
        }
    }

    private static Dictionary<string, BlockTypeDefinition> BuildDefinitions() => new()
    {
        [BlockTypes.Hero] = new BlockTypeDefinition
        {
            Type = BlockTypes.Hero,
            Label = "Hero",
            Icon = "pi-image",
            Fields =
            [
                new BlockFieldDefinition { Key = "title", Label = "Title", FieldType = "text" },
                new BlockFieldDefinition { Key = "subtitle", Label = "Subtitle", FieldType = "textarea" },
                new BlockFieldDefinition { Key = "imageUrl", Label = "Background Image", FieldType = "image" },
                new BlockFieldDefinition { Key = "ctaText", Label = "Button Text", FieldType = "text" },
                new BlockFieldDefinition { Key = "ctaLink", Label = "Button Link", FieldType = "text" }
            ]
        },
        [BlockTypes.Intro] = new BlockTypeDefinition
        {
            Type = BlockTypes.Intro,
            Label = "Intro",
            Icon = "pi-align-left",
            Fields =
            [
                new BlockFieldDefinition { Key = "headline", Label = "Headline", FieldType = "text" },
                new BlockFieldDefinition { Key = "text", Label = "Intro Text", FieldType = "textarea" }
            ]
        },
        [BlockTypes.RichText] = new BlockTypeDefinition
        {
            Type = BlockTypes.RichText,
            Label = "Rich Text",
            Icon = "pi-file-edit",
            Fields =
            [
                new BlockFieldDefinition { Key = "html", Label = "Content (HTML)", FieldType = "html" }
            ]
        },
        [BlockTypes.Highlights] = new BlockTypeDefinition
        {
            Type = BlockTypes.Highlights,
            Label = "Highlights",
            Icon = "pi-list",
            Fields =
            [
                new BlockFieldDefinition { Key = "title", Label = "Section Title", FieldType = "text" },
                new BlockFieldDefinition { Key = "items", Label = "Bullet Points", FieldType = "string-list" }
            ]
        },
        [BlockTypes.Cta] = new BlockTypeDefinition
        {
            Type = BlockTypes.Cta,
            Label = "Call to Action",
            Icon = "pi-external-link",
            Fields =
            [
                new BlockFieldDefinition { Key = "text", Label = "Button Text", FieldType = "text", Required = true },
                new BlockFieldDefinition { Key = "link", Label = "Link", FieldType = "text" },
                new BlockFieldDefinition { Key = "style", Label = "Style", FieldType = "select" }
            ]
        },
        [BlockTypes.ProductGrid] = new BlockTypeDefinition
        {
            Type = BlockTypes.ProductGrid,
            Label = "Product Grid",
            Icon = "pi-shopping-bag",
            Fields =
            [
                new BlockFieldDefinition { Key = "title", Label = "Section Title", FieldType = "text" },
                new BlockFieldDefinition { Key = "limit", Label = "Max Products (0 = all)", FieldType = "number" },
                new BlockFieldDefinition { Key = "showViewAll", Label = "Show View All Link", FieldType = "boolean" }
            ]
        },
        [BlockTypes.GalleryGrid] = new BlockTypeDefinition
        {
            Type = BlockTypes.GalleryGrid,
            Label = "Gallery Grid",
            Icon = "pi-images",
            Fields =
            [
                new BlockFieldDefinition { Key = "title", Label = "Section Title", FieldType = "text" }
            ]
        },
        [BlockTypes.ContactInfo] = new BlockTypeDefinition
        {
            Type = BlockTypes.ContactInfo,
            Label = "Contact Info",
            Icon = "pi-phone",
            Fields =
            [
                new BlockFieldDefinition { Key = "title", Label = "Section Title", FieldType = "text" },
                new BlockFieldDefinition { Key = "showWhatsapp", Label = "Show WhatsApp Button", FieldType = "boolean" }
            ]
        },
        [BlockTypes.MapEmbed] = new BlockTypeDefinition
        {
            Type = BlockTypes.MapEmbed,
            Label = "Map Embed",
            Icon = "pi-map",
            Fields =
            [
                new BlockFieldDefinition { Key = "showMap", Label = "Show Google Maps", FieldType = "boolean" }
            ]
        },
        [BlockTypes.OpeningHours] = new BlockTypeDefinition
        {
            Type = BlockTypes.OpeningHours,
            Label = "Opening Hours",
            Icon = "pi-clock",
            Fields =
            [
                new BlockFieldDefinition { Key = "title", Label = "Section Title", FieldType = "text" }
            ]
        },
        [BlockTypes.Image] = new BlockTypeDefinition
        {
            Type = BlockTypes.Image,
            Label = "Image",
            Icon = "pi-image",
            Fields =
            [
                new BlockFieldDefinition { Key = "imageUrl", Label = "Image", FieldType = "image" },
                new BlockFieldDefinition { Key = "alt", Label = "Alt Text", FieldType = "text" },
                new BlockFieldDefinition { Key = "caption", Label = "Caption", FieldType = "text" }
            ]
        }
    };
}

public class CssSanitizerService
{
    private const int MaxLength = 10_000;
    private static readonly Regex DisallowedPattern = new(
        @"@import|expression\s*\(|javascript:|behavior\s*:|-moz-binding",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public string Sanitize(string? css)
    {
        if (string.IsNullOrWhiteSpace(css))
        {
            return string.Empty;
        }

        var trimmed = css.Trim();
        if (trimmed.Length > MaxLength)
        {
            throw new InvalidOperationException($"Custom CSS exceeds maximum length of {MaxLength} characters.");
        }

        if (DisallowedPattern.IsMatch(trimmed))
        {
            throw new InvalidOperationException("Custom CSS contains disallowed constructs.");
        }

        return trimmed;
    }
}
