using System.Text.Json;
using Selora.Core.Enums;
using Selora.Core.Models;

namespace Selora.Infrastructure.Services;

public static class PageContentMigrator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static PageContentEnvelope MigrateToV2(PageType pageType, string contentJson)
    {
        if (TryParseV2(contentJson, out var envelope))
        {
            NormalizeEnvelope(envelope);
            return envelope;
        }

        return pageType switch
        {
            PageType.Home => MigrateHome(contentJson),
            PageType.About => MigrateAbout(contentJson),
            PageType.Products => MigrateProducts(contentJson),
            PageType.Gallery => MigrateGallery(contentJson),
            PageType.Contact => MigrateContact(contentJson),
            _ => new PageContentEnvelope { Version = 2, Layout = "default" }
        };
    }

    public static bool IsV2(string contentJson)
    {
        if (string.IsNullOrWhiteSpace(contentJson) || contentJson == "{}")
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(contentJson);
            if (doc.RootElement.TryGetProperty("version", out var version) && version.GetInt32() >= 2)
            {
                return true;
            }

            return doc.RootElement.TryGetProperty("blocks", out _);
        }
        catch
        {
            return false;
        }
    }

    private static bool TryParseV2(string contentJson, out PageContentEnvelope envelope)
    {
        envelope = new PageContentEnvelope();
        if (!IsV2(contentJson))
        {
            return false;
        }

        try
        {
            envelope = JsonSerializer.Deserialize<PageContentEnvelope>(contentJson, JsonOptions)
                       ?? new PageContentEnvelope { Version = 2 };
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void NormalizeEnvelope(PageContentEnvelope envelope)
    {
        envelope.Version = 2;
        envelope.Blocks = envelope.Blocks
            .OrderBy(b => b.Order)
            .Select((b, i) =>
            {
                b.Order = i;
                if (string.IsNullOrWhiteSpace(b.Id))
                {
                    b.Id = Guid.NewGuid().ToString("N");
                }

                return b;
            })
            .ToList();
    }

    private static PageContentEnvelope MigrateHome(string contentJson)
    {
        var legacy = Deserialize<HomePageContent>(contentJson) ?? new HomePageContent();
        var blocks = new List<ContentBlock>
        {
            CreateBlock(BlockTypes.Hero, 0, new HeroBlockProps
            {
                Title = legacy.HeroTitle,
                Subtitle = legacy.HeroSubtitle,
                ImageUrl = legacy.HeroImageUrl,
                CtaText = string.IsNullOrWhiteSpace(legacy.CtaText) ? "Contact Us" : legacy.CtaText,
                CtaLink = legacy.CtaLink
            })
        };

        if (!string.IsNullOrWhiteSpace(legacy.CtaText))
        {
            blocks.Add(CreateBlock(BlockTypes.Cta, 1, new CtaBlockProps
            {
                Text = legacy.CtaText,
                Link = legacy.CtaLink ?? "contact.html"
            }));
        }

        blocks.Add(CreateBlock(BlockTypes.ProductGrid, blocks.Count, new ProductGridBlockProps()));

        return new PageContentEnvelope
        {
            Version = 2,
            Layout = "default",
            Blocks = blocks
        };
    }

    private static PageContentEnvelope MigrateAbout(string contentJson)
    {
        var legacy = Deserialize<AboutPageContent>(contentJson) ?? new AboutPageContent();
        var blocks = new List<ContentBlock>
        {
            CreateBlock(BlockTypes.Intro, 0, new IntroBlockProps { Headline = legacy.Headline }),
            CreateBlock(BlockTypes.RichText, 1, new RichTextBlockProps { Html = legacy.StoryHtml })
        };

        if (legacy.Highlights.Count > 0)
        {
            blocks.Add(CreateBlock(BlockTypes.Highlights, 2, new HighlightsBlockProps { Items = legacy.Highlights }));
        }

        return new PageContentEnvelope
        {
            Version = 2,
            Layout = "split",
            Blocks = blocks
        };
    }

    private static PageContentEnvelope MigrateProducts(string contentJson)
    {
        var legacy = Deserialize<ProductsPageContent>(contentJson) ?? new ProductsPageContent();
        return new PageContentEnvelope
        {
            Version = 2,
            Layout = "default",
            Blocks =
            [
                CreateBlock(BlockTypes.Intro, 0, new IntroBlockProps { Text = legacy.IntroText }),
                CreateBlock(BlockTypes.ProductGrid, 1, new ProductGridBlockProps { Limit = 0, ShowViewAll = false })
            ]
        };
    }

    private static PageContentEnvelope MigrateGallery(string contentJson)
    {
        var legacy = Deserialize<GalleryPageContent>(contentJson) ?? new GalleryPageContent();
        return new PageContentEnvelope
        {
            Version = 2,
            Layout = "default",
            Blocks =
            [
                CreateBlock(BlockTypes.Intro, 0, new IntroBlockProps { Text = legacy.IntroText }),
                CreateBlock(BlockTypes.GalleryGrid, 1, new GalleryGridBlockProps())
            ]
        };
    }

    private static PageContentEnvelope MigrateContact(string contentJson)
    {
        var legacy = Deserialize<ContactPageContent>(contentJson) ?? new ContactPageContent();
        var blocks = new List<ContentBlock>
        {
            CreateBlock(BlockTypes.Intro, 0, new IntroBlockProps { Text = legacy.IntroText }),
            CreateBlock(BlockTypes.ContactInfo, 1, new ContactInfoBlockProps()),
            CreateBlock(BlockTypes.OpeningHours, 2, new OpeningHoursBlockProps())
        };

        if (legacy.ShowMap)
        {
            blocks.Add(CreateBlock(BlockTypes.MapEmbed, 3, new MapEmbedBlockProps { ShowMap = true }));
        }

        return new PageContentEnvelope
        {
            Version = 2,
            Layout = "info-map",
            Blocks = blocks
        };
    }

    public static PageContentEnvelope CreateDefault(PageType pageType) =>
        MigrateToV2(pageType, "{}");

    private static ContentBlock CreateBlock<T>(string type, int order, T props) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Type = type,
        Order = order,
        Props = JsonSerializer.SerializeToElement(props, JsonOptions)
    };

    private static T? Deserialize<T>(string json) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }
}
