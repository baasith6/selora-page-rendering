using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops")]
[Authorize]
public class ShopsController : ControllerBase
{
    private readonly IShopService _shopService;

    public ShopsController(IShopService shopService)
    {
        _shopService = shopService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShopListItemDto>>> GetAll(CancellationToken cancellationToken)
    {
        var shops = await _shopService.GetAllAsync(cancellationToken);
        return Ok(shops);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ShopDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var shop = await _shopService.GetByIdAsync(id, cancellationToken);
        return shop is null ? NotFound() : Ok(shop);
    }

    [HttpPost]
    public async Task<ActionResult<ShopDetailDto>> Create(
        [FromBody] CreateShopRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var shop = await _shopService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = shop.Id }, shop);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ShopDetailDto>> Update(
        Guid id,
        [FromBody] UpdateShopRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var shop = await _shopService.UpdateAsync(id, request, cancellationToken);
            return shop is null ? NotFound() : Ok(shop);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        var archived = await _shopService.ArchiveAsync(id, cancellationToken);
        return archived ? NoContent() : NotFound();
    }

    [HttpPost("validate-slug")]
    public async Task<ActionResult<SlugValidationResult>> ValidateSlug(
        [FromBody] ValidateSlugRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _shopService.ValidateSlugAsync(request.Slug, request.ExcludeShopId, cancellationToken);
        return Ok(result);
    }
}
