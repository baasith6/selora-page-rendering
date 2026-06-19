using Selora.Core.Enums;
using Selora.Core.Models;
using Selora.Core.Models.SiteGeneration;
using Selora.Infrastructure.Services;
using Xunit;

namespace Selora.Infrastructure.Tests;

public class BlockRegistryTests
{
    private readonly BlockRegistryService _registry = new();

    [Fact]
    public void Validate_AcceptsHomeHeroBlock()
    {
        var envelope = new PageContentEnvelope
        {
            Version = 2,
            Layout = "default",
            Blocks =
            [
                new ContentBlock
                {
                    Id = "a",
                    Type = BlockTypes.Hero,
                    Order = 0,
                    Props = System.Text.Json.JsonSerializer.SerializeToElement(new HeroBlockProps { Title = "Hello" })
                }
            ]
        };

        var result = _registry.Normalize(PageType.Home, envelope);
        Assert.Single(result.Blocks);
    }

    [Fact]
    public void Validate_RejectsUnknownBlockOnContactPage()
    {
        var envelope = new PageContentEnvelope
        {
            Version = 2,
            Layout = "info-map",
            Blocks =
            [
                new ContentBlock
                {
                    Id = "a",
                    Type = BlockTypes.Hero,
                    Order = 0,
                    Props = System.Text.Json.JsonSerializer.SerializeToElement(new HeroBlockProps())
                }
            ]
        };

        Assert.Throws<InvalidOperationException>(() => _registry.Normalize(PageType.Contact, envelope));
    }
}

public class PageContentMigratorTests
{
    [Fact]
    public void MigrateAbout_PreservesStoryHtml()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new AboutPageContent
        {
            Headline = "About Us",
            StoryHtml = "<p>Our story</p>",
            Highlights = ["Fast delivery"]
        });

        var envelope = PageContentMigrator.MigrateToV2(PageType.About, json);
        Assert.Equal(2, envelope.Version);
        Assert.Equal("split", envelope.Layout);
        Assert.Contains(envelope.Blocks, b => b.Type == BlockTypes.RichText);
    }
}

public class BrandingMergeTests
{
    [Fact]
    public void ParseBranding_ReturnsDefaultsForEmptyJson()
    {
        var branding = ShopSiteModelBuilder.ParseBranding(null);
        Assert.Equal(LogoPlacement.Nav, branding.LogoPlacement);
        Assert.Empty(branding.CustomCss);
    }
}

public class CssSanitizerTests
{
    private readonly CssSanitizerService _sanitizer = new();

    [Fact]
    public void Sanitize_RejectsImport()
    {
        Assert.Throws<InvalidOperationException>(() => _sanitizer.Sanitize("@import url('x.css');"));
    }

    [Fact]
    public void Sanitize_AllowsSimpleRules()
    {
        var css = ".hero { color: red; }";
        Assert.Equal(css, _sanitizer.Sanitize(css));
    }
}
