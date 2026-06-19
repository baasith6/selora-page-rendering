using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops/{shopId:guid}/branding")]
[Authorize]
public class ShopBrandingController : ControllerBase
{
    private readonly IBrandingService _brandingService;

    public ShopBrandingController(IBrandingService brandingService)
    {
        _brandingService = brandingService;
    }

    [HttpGet]
    public async Task<ActionResult<ShopBrandingDto>> Get(Guid shopId, CancellationToken cancellationToken)
    {
        var branding = await _brandingService.GetAsync(shopId, cancellationToken);
        return branding is null ? NotFound() : Ok(branding);
    }

    [HttpPut]
    public async Task<ActionResult<ShopBrandingDto>> Update(
        Guid shopId,
        [FromBody] UpdateShopBrandingRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var branding = await _brandingService.UpdateAsync(shopId, request, cancellationToken);
            return branding is null ? NotFound() : Ok(branding);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }
}
