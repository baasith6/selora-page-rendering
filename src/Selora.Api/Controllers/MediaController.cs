using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Selora.Core.DTOs;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Configuration;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops/{shopId:guid}/media")]
[Authorize]
public class ShopMediaController : ControllerBase
{
    private readonly IMediaService _mediaService;
    private readonly MediaStorageSettings _settings;

    public ShopMediaController(IMediaService mediaService, IOptions<MediaStorageSettings> settings)
    {
        _mediaService = mediaService;
        _settings = settings.Value;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MediaFileDto>>> GetAll(
        Guid shopId,
        [FromQuery] MediaUsageType? usageType,
        CancellationToken cancellationToken)
    {
        var files = await _mediaService.GetByShopAsync(shopId, usageType, cancellationToken);
        return Ok(files);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<MediaFileDto>> Upload(
        Guid shopId,
        IFormFile file,
        [FromForm] MediaUsageType usageType = MediaUsageType.General,
        [FromForm] string? altText = null,
        CancellationToken cancellationToken = default)
    {
        if (file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse("File is empty."));
        }

        var maxBytes = _settings.MaxUploadSizeMb * 1024L * 1024L;
        if (file.Length > maxBytes)
        {
            return BadRequest(new ApiErrorResponse($"File exceeds maximum size of {_settings.MaxUploadSizeMb} MB."));
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var media = await _mediaService.UploadAsync(
                shopId,
                stream,
                file.FileName,
                file.ContentType,
                usageType,
                altText,
                cancellationToken);

            return Ok(media);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }
}

[ApiController]
[Route("api/admin/media")]
[Authorize]
public class MediaController : ControllerBase
{
    private readonly IMediaService _mediaService;

    public MediaController(IMediaService mediaService)
    {
        _mediaService = mediaService;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MediaFileDto>> Update(
        Guid id,
        [FromBody] UpdateMediaRequest request,
        CancellationToken cancellationToken)
    {
        var media = await _mediaService.UpdateAsync(id, request, cancellationToken);
        return media is null ? NotFound() : Ok(media);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _mediaService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
