using Selora.Core.Models;

namespace Selora.Core.DTOs;

public record ShopBrandingDto(
    Guid ShopId,
    Guid ThemeId,
    string ThemeKey,
    IReadOnlyDictionary<string, string> DefaultColors,
    IReadOnlyDictionary<string, string> DefaultFonts,
    IReadOnlyDictionary<string, string> Colors,
    IReadOnlyDictionary<string, string> Fonts,
    LogoPlacement LogoPlacement,
    BannerPlacement BannerPlacement,
    string CustomCss,
    IReadOnlyDictionary<string, string> PageLayouts,
    IReadOnlyDictionary<string, List<ThemeLayoutOption>> AvailableLayouts);

public record UpdateShopBrandingRequest(
    Guid? ThemeId,
    Dictionary<string, string>? Colors,
    Dictionary<string, string>? Fonts,
    LogoPlacement LogoPlacement,
    BannerPlacement BannerPlacement,
    string? CustomCss,
    Dictionary<string, string>? PageLayouts);

public record ThemeManifestDto(
    Guid Id,
    string ThemeName,
    string ThemeKey,
    string? PreviewImageUrl,
    ThemeManifestModel Manifest);

public record BlockRegistryDto(
    IReadOnlyDictionary<string, BlockTypeDefinition> Definitions,
    IReadOnlyDictionary<string, IReadOnlyList<string>> AllowedByPageType);

public record PreviewDraftResult(
    Guid ShopId,
    string ShopSlug,
    string PreviewUrl,
    DateTime GeneratedAt);
