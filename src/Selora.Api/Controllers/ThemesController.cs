using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/themes")]
[Authorize]
public class ThemesController : ControllerBase
{
    private readonly IThemeService _themeService;

    public ThemesController(IThemeService themeService)
    {
        _themeService = themeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var themes = await _themeService.GetActiveThemesAsync(cancellationToken);
        return Ok(themes);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var theme = await _themeService.GetByIdAsync(id, cancellationToken);
        return theme is null ? NotFound() : Ok(theme);
    }

    [HttpGet("{id:guid}/manifest")]
    public async Task<IActionResult> GetManifest(Guid id, CancellationToken cancellationToken)
    {
        var manifest = await _themeService.GetManifestAsync(id, cancellationToken);
        return manifest is null ? NotFound() : Ok(manifest);
    }
}
