using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/settings")]
[Authorize]
public class PlatformSettingsController : ControllerBase
{
    private readonly IPlatformSettingsService _settings;

    public PlatformSettingsController(IPlatformSettingsService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var settings = await _settings.GetAsync(cancellationToken);
        return Ok(settings);
    }
}
