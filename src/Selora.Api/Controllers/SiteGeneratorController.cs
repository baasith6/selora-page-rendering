using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops/{shopId:guid}/site")]
[Authorize]
public class SiteGeneratorController : ControllerBase
{
    private readonly IStaticSiteGenerator _generator;

    public SiteGeneratorController(IStaticSiteGenerator generator)
    {
        _generator = generator;
    }

    /// <summary>
    /// Generates a static site locally and returns the preview URL.
    /// Full deployment tracking arrives in Phase 1D.
    /// </summary>
    [HttpPost("generate")]
    public async Task<ActionResult<SiteGenerationResult>> Generate(
        Guid shopId,
        [FromQuery] bool uploadToR2 = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _generator.GenerateAsync(
                shopId,
                new SiteGenerationOptions(
                    uploadToR2 ? SiteOutputTarget.R2 : SiteOutputTarget.Local,
                    IsPreview: true),
                cancellationToken);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpPost("preview-draft")]
    public async Task<ActionResult<PreviewDraftResult>> PreviewDraft(
        Guid shopId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _generator.GenerateAsync(
                shopId,
                new SiteGenerationOptions(
                    SiteOutputTarget.Local,
                    IsPreview: true,
                    IsDraft: true),
                cancellationToken);

            return Ok(new PreviewDraftResult(
                result.ShopId,
                result.ShopSlug,
                result.PreviewUrl,
                result.GeneratedAt));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }
}
