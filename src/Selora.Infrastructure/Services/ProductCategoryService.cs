using Microsoft.EntityFrameworkCore;
using Selora.Core.DTOs;
using Selora.Core.Entities;
using Selora.Core.Interfaces;
using Selora.Core.Services;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class ProductCategoryService : IProductCategoryService
{
    private readonly SeloraDbContext _db;

    public ProductCategoryService(SeloraDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProductCategoryDto>> GetByShopAsync(
        Guid shopId,
        CancellationToken cancellationToken = default)
    {
        return await _db.ProductCategories
            .AsNoTracking()
            .Where(c => c.ShopId == shopId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => Map(c))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductCategoryDto> CreateAsync(
        Guid shopId,
        CreateProductCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.Shops.AnyAsync(s => s.Id == shopId, cancellationToken))
        {
            throw new InvalidOperationException("Shop not found.");
        }

        var slug = await ResolveSlugAsync(shopId, request.Name, request.Slug, null, cancellationToken);
        var category = new ProductCategory
        {
            Id = Guid.NewGuid(),
            ShopId = shopId,
            Name = request.Name.Trim(),
            Slug = slug,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };

        _db.ProductCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);
        return Map(category);
    }

    public async Task<ProductCategoryDto?> UpdateAsync(
        Guid id,
        UpdateProductCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var slug = await ResolveSlugAsync(category.ShopId, request.Name, request.Slug, id, cancellationToken);
        category.Name = request.Name.Trim();
        category.Slug = slug;
        category.SortOrder = request.SortOrder;
        await _db.SaveChangesAsync(cancellationToken);
        return Map(category);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return false;
        }

        var products = await _db.Products
            .Where(p => p.ProductCategoryId == id)
            .ToListAsync(cancellationToken);

        foreach (var product in products)
        {
            product.ProductCategoryId = null;
        }

        _db.ProductCategories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<string> ResolveSlugAsync(
        Guid shopId,
        string name,
        string? slug,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var baseSlug = SlugValidator.Normalize(string.IsNullOrWhiteSpace(slug) ? name : slug);
        if (baseSlug.Length < 2)
        {
            baseSlug = $"category-{Guid.NewGuid():N}"[..12];
        }

        var candidate = baseSlug;
        var suffix = 1;
        while (await _db.ProductCategories.AnyAsync(
                   c => c.ShopId == shopId && c.Slug == candidate && c.Id != excludeId,
                   cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }

    private static ProductCategoryDto Map(ProductCategory category) => new(
        category.Id,
        category.ShopId,
        category.Name,
        category.Slug,
        category.SortOrder);
}
