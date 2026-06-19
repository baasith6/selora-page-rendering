namespace Selora.Core.Constants;

public static class ReservedSlugs
{
    public static readonly HashSet<string> Values = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "api", "www", "mail", "support", "billing",
        "dashboard", "preview", "static", "assets", "health"
    };
}

public static class PlatformSettingKeys
{
    public const string PlatformDomain = "PlatformDomain";
    public const string PreviewBasePath = "PreviewBasePath";
    public const string MaxUploadSizeMb = "MaxUploadSizeMb";
    public const string AnalyticsScriptUrl = "AnalyticsScriptUrl";
}

public static class DefaultPageDefinitions
{
    public static readonly (string Title, string Slug, Enums.PageType Type, int Order)[] Pages =
    [
        ("Home", "home", Enums.PageType.Home, 0),
        ("About", "about", Enums.PageType.About, 1),
        ("Products", "products", Enums.PageType.Products, 2),
        ("Gallery", "gallery", Enums.PageType.Gallery, 3),
        ("Contact", "contact", Enums.PageType.Contact, 4)
    ];
}
