namespace Selora.Core.Models;

public class ShopBrandingModel
{
    public Dictionary<string, string> Colors { get; set; } = new();
    public Dictionary<string, string> Fonts { get; set; } = new();
    public LogoPlacement LogoPlacement { get; set; } = LogoPlacement.Nav;
    public BannerPlacement BannerPlacement { get; set; } = BannerPlacement.Hero;
    public string CustomCss { get; set; } = string.Empty;
    public Dictionary<string, string> PageLayouts { get; set; } = new();
}

public class ThemeLayoutOption
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool Default { get; set; }
}

public class ThemeManifestModel
{
    public string Name { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0";
    public Dictionary<string, string> Colors { get; set; } = new();
    public Dictionary<string, string> Fonts { get; set; } = new();
    public Dictionary<string, List<ThemeLayoutOption>> Layouts { get; set; } = new();
    public string? PreviewImageUrl { get; set; }
}
