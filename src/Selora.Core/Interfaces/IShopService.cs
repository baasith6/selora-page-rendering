using Selora.Core.DTOs;

namespace Selora.Core.Interfaces;

public interface IShopService
{
    Task<IReadOnlyList<ShopListItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShopDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ShopDetailDto> CreateAsync(CreateShopRequest request, CancellationToken cancellationToken = default);
    Task<ShopDetailDto?> UpdateAsync(Guid id, UpdateShopRequest request, CancellationToken cancellationToken = default);
    Task<bool> ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SlugValidationResult> ValidateSlugAsync(string slug, Guid? excludeShopId = null, CancellationToken cancellationToken = default);
}

public interface IThemeService
{
    Task<IReadOnlyList<ThemeDto>> GetActiveThemesAsync(CancellationToken cancellationToken = default);
    Task<ThemeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ThemeManifestDto?> GetManifestAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBrandingService
{
    Task<ShopBrandingDto?> GetAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<ShopBrandingDto?> UpdateAsync(Guid shopId, UpdateShopBrandingRequest request, CancellationToken cancellationToken = default);
}
