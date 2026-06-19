using Selora.Core.Enums;

namespace Selora.Core.DTOs;

public record ThemeDto(
    Guid Id,
    string ThemeName,
    string ThemeKey,
    string? PreviewImageUrl,
    bool IsActive);

public record ShopListItemDto(
    Guid Id,
    string ShopName,
    string Slug,
    string ThemeName,
    ShopStatus Status,
    DateTime UpdatedAt);

public record ShopDetailDto(
    Guid Id,
    string ShopName,
    string Slug,
    Guid ThemeId,
    string ThemeName,
    string? LogoUrl,
    string? BannerImageUrl,
    string? Phone,
    string? WhatsappNumber,
    string? Email,
    string? Address,
    string? GoogleMapsUrl,
    string? FacebookUrl,
    string? InstagramUrl,
    string? TikTokUrl,
    string? Description,
    string? OpeningHoursJson,
    string? WhatsappMessageTemplate,
    ShopStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateShopRequest(
    string ShopName,
    string? Slug,
    Guid ThemeId,
    string? Phone,
    string? WhatsappNumber,
    string? Email,
    string? Address,
    string? GoogleMapsUrl,
    string? FacebookUrl,
    string? InstagramUrl,
    string? TikTokUrl,
    string? Description,
    string? WhatsappMessageTemplate);

public record UpdateShopRequest(
    string ShopName,
    string Slug,
    Guid ThemeId,
    string? LogoUrl,
    string? BannerImageUrl,
    string? Phone,
    string? WhatsappNumber,
    string? Email,
    string? Address,
    string? GoogleMapsUrl,
    string? FacebookUrl,
    string? InstagramUrl,
    string? TikTokUrl,
    string? Description,
    string? OpeningHoursJson,
    string? WhatsappMessageTemplate,
    ShopStatus Status);

public record SlugValidationResult(bool IsValid, string? NormalizedSlug, string? Error);

public record ValidateSlugRequest(string Slug, Guid? ExcludeShopId = null);
