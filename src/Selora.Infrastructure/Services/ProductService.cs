using Microsoft.EntityFrameworkCore;
using Selora.Core.DTOs;
using Selora.Core.Entities;
using Selora.Core.Interfaces;
using Selora.Core.Services;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly SeloraDbContext _db;
    private readonly IHtmlSanitizerService _sanitizer;

    public ProductService(SeloraDbContext db, IHtmlSanitizerService sanitizer)
    {
        _db = db;
        _sanitizer = sanitizer;
    }

    public async Task<IReadOnlyList<ProductDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        return await _db.Products
            .AsNoTracking()
            .Include(p => p.ProductCategory)
            .Where(p => p.ShopId == shopId)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Name)
            .Select(p => Map(p))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.ProductCategory)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return product is null ? null : Map(product);
    }

    public async Task<ProductDto> CreateAsync(Guid shopId, CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (!await _db.Shops.AnyAsync(s => s.Id == shopId, cancellationToken))
        {
            throw new InvalidOperationException("Shop not found.");
        }

        var slug = await ResolveProductSlugAsync(shopId, request.Name, request.Slug, null, cancellationToken);
        var categoryName = await ResolveCategoryNameAsync(shopId, request.ProductCategoryId, request.Category, cancellationToken);
        var now = DateTime.UtcNow;

        var product = new Product
        {
            Id = Guid.NewGuid(),
            ShopId = shopId,
            Name = request.Name.Trim(),
            Slug = slug,
            Price = request.Price,
            Description = _sanitizer.Sanitize(request.Description),
            Category = categoryName,
            ProductCategoryId = request.ProductCategoryId,
            ImageUrl = request.ImageUrl?.Trim(),
            IsAvailable = request.IsAvailable,
            SortOrder = request.SortOrder,
            WhatsappMessageTemplate = request.WhatsappMessageTemplate?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task<ProductDto?> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var slug = await ResolveProductSlugAsync(product.ShopId, request.Name, request.Slug, id, cancellationToken);
        var categoryName = await ResolveCategoryNameAsync(product.ShopId, request.ProductCategoryId, request.Category, cancellationToken);

        product.Name = request.Name.Trim();
        product.Slug = slug;
        product.Price = request.Price;
        product.Description = _sanitizer.Sanitize(request.Description);
        product.Category = categoryName;
        product.ProductCategoryId = request.ProductCategoryId;
        product.ImageUrl = request.ImageUrl?.Trim();
        product.IsAvailable = request.IsAvailable;
        product.SortOrder = request.SortOrder;
        product.WhatsappMessageTemplate = request.WhatsappMessageTemplate?.Trim();
        product.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<string> ResolveProductSlugAsync(
        Guid shopId,
        string name,
        string? slug,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var baseSlug = SlugValidator.Normalize(string.IsNullOrWhiteSpace(slug) ? name : slug);
        if (baseSlug.Length < 2)
        {
            baseSlug = $"product-{Guid.NewGuid():N}"[..12];
        }

        var candidate = baseSlug;
        var suffix = 1;
        while (await _db.Products.AnyAsync(
                   p => p.ShopId == shopId && p.Slug == candidate && p.Id != excludeId,
                   cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }

    private async Task<string?> ResolveCategoryNameAsync(
        Guid shopId,
        Guid? categoryId,
        string? fallbackCategory,
        CancellationToken cancellationToken)
    {
        if (categoryId.HasValue)
        {
            var category = await _db.ProductCategories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == categoryId.Value && c.ShopId == shopId, cancellationToken);

            if (category is null)
            {
                throw new InvalidOperationException("Product category not found.");
            }

            return category.Name;
        }

        return fallbackCategory?.Trim();
    }

    private static ProductDto Map(Product product) => new(
        product.Id,
        product.ShopId,
        product.Name,
        product.Slug,
        product.Price,
        product.Description,
        product.Category ?? product.ProductCategory?.Name,
        product.ProductCategoryId,
        product.ImageUrl,
        product.IsAvailable,
        product.SortOrder,
        product.WhatsappMessageTemplate,
        product.UpdatedAt);
}
