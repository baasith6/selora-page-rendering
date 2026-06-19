using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops/{shopId:guid}/pages")]
[Authorize]
public class ShopPagesController : ControllerBase
{
    private readonly IPageService _pageService;

    public ShopPagesController(IPageService pageService)
    {
        _pageService = pageService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PageDto>>> GetAll(Guid shopId, CancellationToken cancellationToken)
    {
        var pages = await _pageService.GetByShopAsync(shopId, cancellationToken);
        return Ok(pages);
    }

    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder(Guid shopId, [FromBody] ReorderPagesRequest request, CancellationToken cancellationToken)
    {
        var ok = await _pageService.ReorderAsync(shopId, request, cancellationToken);
        return ok ? NoContent() : NotFound();
    }

    [HttpGet("block-registry")]
    public ActionResult<BlockRegistryDto> GetBlockRegistry()
    {
        return Ok(_pageService.GetBlockRegistry());
    }
}

[ApiController]
[Route("api/admin/pages")]
[Authorize]
public class PagesController : ControllerBase
{
    private readonly IPageService _pageService;

    public PagesController(IPageService pageService)
    {
        _pageService = pageService;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PageDto>> Update(Guid id, [FromBody] UpdatePageRequest request, CancellationToken cancellationToken)
    {
        var page = await _pageService.UpdateAsync(id, request, cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }
}
