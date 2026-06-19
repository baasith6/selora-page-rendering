namespace Selora.Core.Models;

public class HomePageContent
{
    public string HeroTitle { get; set; } = string.Empty;
    public string HeroSubtitle { get; set; } = string.Empty;
    public string? HeroImageUrl { get; set; }
    public string CtaText { get; set; } = "Contact Us";
    public string? CtaLink { get; set; }
}

public class AboutPageContent
{
    public string Headline { get; set; } = string.Empty;
    public string StoryHtml { get; set; } = string.Empty;
    public List<string> Highlights { get; set; } = [];
}

public class ProductsPageContent
{
    public string IntroText { get; set; } = string.Empty;
}

public class GalleryPageContent
{
    public string IntroText { get; set; } = string.Empty;
}

public class ContactPageContent
{
    public string IntroText { get; set; } = string.Empty;
    public bool ShowMap { get; set; } = true;
}

public class OpeningHoursEntry
{
    public string Day { get; set; } = string.Empty;
    public bool IsOpen { get; set; } = true;
    public string? Open { get; set; }
    public string? Close { get; set; }
}

public static class OpeningHoursDefaults
{
    public static readonly string[] Days =
        ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

    public static List<OpeningHoursEntry> CreateDefault() =>
        Days.Select(d => new OpeningHoursEntry
        {
            Day = d,
            IsOpen = d is not ("Saturday" or "Sunday"),
            Open = "09:00",
            Close = "17:00"
        }).ToList();
}
