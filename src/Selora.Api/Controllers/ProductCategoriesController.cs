using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops/{shopId:guid}/product-categories")]
[Authorize]
public class ShopProductCategoriesController : ControllerBase
{
    private readonly IProductCategoryService _categories;

    public ShopProductCategoriesController(IProductCategoryService categories)
    {
        _categories = categories;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductCategoryDto>>> GetAll(
        Guid shopId,
        CancellationToken cancellationToken)
    {
        var items = await _categories.GetByShopAsync(shopId, cancellationToken);
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<ProductCategoryDto>> Create(
        Guid shopId,
        [FromBody] CreateProductCategoryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var category = await _categories.CreateAsync(shopId, request, cancellationToken);
            return Created($"/api/admin/product-categories/{category.Id}", category);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }
}

[ApiController]
[Route("api/admin/product-categories")]
[Authorize]
public class ProductCategoriesController : ControllerBase
{
    private readonly IProductCategoryService _categories;

    public ProductCategoriesController(IProductCategoryService categories)
    {
        _categories = categories;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductCategoryDto>> Update(
        Guid id,
        [FromBody] UpdateProductCategoryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var category = await _categories.UpdateAsync(id, request, cancellationToken);
            return category is null ? NotFound() : Ok(category);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _categories.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
