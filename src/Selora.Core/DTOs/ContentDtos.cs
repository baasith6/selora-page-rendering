using Selora.Core.Enums;

namespace Selora.Core.DTOs;

public record PageDto(
    Guid Id,
    Guid ShopId,
    PageType PageType,
    string Title,
    string Slug,
    string? MetaTitle,
    string? MetaDescription,
    object Content,
    int SortOrder,
    bool IsActive,
    DateTime UpdatedAt);

public record UpdatePageRequest(
    string Title,
    string? MetaTitle,
    string? MetaDescription,
    object Content,
    bool IsActive);

public record ReorderPageItem(Guid Id, int SortOrder, bool IsActive);

public record ReorderPagesRequest(IReadOnlyList<ReorderPageItem> Pages);

public record ProductDto(
    Guid Id,
    Guid ShopId,
    string Name,
    string Slug,
    decimal Price,
    string? Description,
    string? Category,
    Guid? ProductCategoryId,
    string? ImageUrl,
    bool IsAvailable,
    int SortOrder,
    string? WhatsappMessageTemplate,
    DateTime UpdatedAt);

public record CreateProductRequest(
    string Name,
    string? Slug,
    decimal Price,
    string? Description,
    string? Category,
    Guid? ProductCategoryId,
    string? ImageUrl,
    bool IsAvailable,
    int SortOrder,
    string? WhatsappMessageTemplate);

public record UpdateProductRequest(
    string Name,
    string Slug,
    decimal Price,
    string? Description,
    string? Category,
    Guid? ProductCategoryId,
    string? ImageUrl,
    bool IsAvailable,
    int SortOrder,
    string? WhatsappMessageTemplate);

public record ProductCategoryDto(
    Guid Id,
    Guid ShopId,
    string Name,
    string Slug,
    int SortOrder);

public record CreateProductCategoryRequest(string Name, string? Slug, int SortOrder);

public record UpdateProductCategoryRequest(string Name, string Slug, int SortOrder);

public record MediaFileDto(
    Guid Id,
    Guid? ShopId,
    string FileName,
    string Url,
    string? ThumbnailUrl,
    string ContentType,
    long SizeBytes,
    MediaUsageType UsageType,
    string? AltText,
    DateTime CreatedAt);

public record UpdateMediaRequest(
    MediaUsageType UsageType,
    string? AltText);
