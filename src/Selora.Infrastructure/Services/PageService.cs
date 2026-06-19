using Microsoft.EntityFrameworkCore;
using Selora.Core.DTOs;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class PageService : IPageService
{
    private readonly SeloraDbContext _db;
    private readonly IHtmlSanitizerService _sanitizer;
    private readonly BlockRegistryService _blockRegistry;

    public PageService(
        SeloraDbContext db,
        IHtmlSanitizerService sanitizer,
        BlockRegistryService blockRegistry)
    {
        _db = db;
        _sanitizer = sanitizer;
        _blockRegistry = blockRegistry;
    }

    public async Task<IReadOnlyList<PageDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        var pages = await _db.Pages
            .AsNoTracking()
            .Where(p => p.ShopId == shopId)
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);

        return pages.Select(Map).ToList();
    }

    public async Task<PageDto?> UpdateAsync(Guid pageId, UpdatePageRequest request, CancellationToken cancellationToken = default)
    {
        var page = await _db.Pages.FirstOrDefaultAsync(p => p.Id == pageId, cancellationToken);
        if (page is null)
        {
            return null;
        }

        var sanitized = PageContentHelper.SanitizeContent(page.PageType, request.Content, _sanitizer);
        page.Title = request.Title.Trim();
        page.MetaTitle = request.MetaTitle?.Trim();
        page.MetaDescription = request.MetaDescription?.Trim();
        page.ContentJson = PageContentHelper.Serialize(page.PageType, sanitized, _blockRegistry);
        page.IsActive = request.IsActive;
        page.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return Map(page);
    }

    public async Task<bool> ReorderAsync(Guid shopId, ReorderPagesRequest request, CancellationToken cancellationToken = default)
    {
        var pages = await _db.Pages.Where(p => p.ShopId == shopId).ToListAsync(cancellationToken);
        if (pages.Count == 0)
        {
            return false;
        }

        foreach (var item in request.Pages)
        {
            var page = pages.FirstOrDefault(p => p.Id == item.Id);
            if (page is null)
            {
                continue;
            }

            page.SortOrder = item.SortOrder;
            page.IsActive = item.IsActive;
            page.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public BlockRegistryDto GetBlockRegistry()
    {
        var allowed = _blockRegistry.GetAllowedBlocks()
            .ToDictionary(
                kvp => kvp.Key.ToString().ToLowerInvariant(),
                kvp => (IReadOnlyList<string>)kvp.Value);

        return new BlockRegistryDto(_blockRegistry.GetAllDefinitions(), allowed);
    }

    private static PageDto Map(Core.Entities.Page page) => new(
        page.Id,
        page.ShopId,
        page.PageType,
        page.Title,
        page.Slug,
        page.MetaTitle,
        page.MetaDescription,
        PageContentHelper.DeserializeEnvelope(page.PageType, page.ContentJson),
        page.SortOrder,
        page.IsActive,
        page.UpdatedAt);
}
