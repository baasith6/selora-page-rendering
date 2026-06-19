using Selora.Core.DTOs;
using Selora.Core.Enums;

namespace Selora.Core.Interfaces;

public interface IPageService
{
    Task<IReadOnlyList<PageDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<PageDto?> UpdateAsync(Guid pageId, UpdatePageRequest request, CancellationToken cancellationToken = default);
    Task<bool> ReorderAsync(Guid shopId, ReorderPagesRequest request, CancellationToken cancellationToken = default);
    BlockRegistryDto GetBlockRegistry();
}

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(Guid shopId, CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto?> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IProductCategoryService
{
    Task<IReadOnlyList<ProductCategoryDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<ProductCategoryDto> CreateAsync(Guid shopId, CreateProductCategoryRequest request, CancellationToken cancellationToken = default);
    Task<ProductCategoryDto?> UpdateAsync(Guid id, UpdateProductCategoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IMediaService
{
    Task<IReadOnlyList<MediaFileDto>> GetByShopAsync(Guid shopId, MediaUsageType? usageType = null, CancellationToken cancellationToken = default);
    Task<MediaFileDto> UploadAsync(Guid shopId, Stream fileStream, string fileName, string contentType, MediaUsageType usageType, string? altText, CancellationToken cancellationToken = default);
    Task<MediaFileDto?> UpdateAsync(Guid id, UpdateMediaRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IHtmlSanitizerService
{
    string Sanitize(string? html);
}
