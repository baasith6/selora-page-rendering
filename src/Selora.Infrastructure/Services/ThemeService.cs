using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class ThemeService : IThemeService
{
    private readonly SeloraDbContext _db;
    private readonly SiteGeneratorSettings _settings;
    private readonly ThemeManifestService _themeManifest;

    public ThemeService(
        SeloraDbContext db,
        IOptions<SiteGeneratorSettings> settings,
        ThemeManifestService themeManifest)
    {
        _db = db;
        _settings = settings.Value;
        _themeManifest = themeManifest;
    }

    public async Task<IReadOnlyList<ThemeDto>> GetActiveThemesAsync(CancellationToken cancellationToken = default)
    {
        var themesRoot = ThemeAvailability.ResolveThemesRoot(_settings);
        var availableKeys = ThemeAvailability.GetAvailableThemeKeys(themesRoot);

        var themes = await _db.Themes
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.ThemeName)
            .Select(t => new ThemeDto(t.Id, t.ThemeName, t.ThemeKey, t.PreviewImageUrl, t.IsActive))
            .ToListAsync(cancellationToken);

        return themes
            .Where(t => availableKeys.Contains(t.ThemeKey))
            .ToList();
    }

    public async Task<ThemeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _db.Themes
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new ThemeDto(t.Id, t.ThemeName, t.ThemeKey, t.PreviewImageUrl, t.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (theme is null)
        {
            return null;
        }

        var themesRoot = ThemeAvailability.ResolveThemesRoot(_settings);
        return ThemeAvailability.IsThemeAvailable(themesRoot, theme.ThemeKey) ? theme : null;
    }

    public async Task<ThemeManifestDto?> GetManifestAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _db.Themes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (theme is null)
        {
            return null;
        }

        var themesRoot = ThemeAvailability.ResolveThemesRoot(_settings);
        if (!ThemeAvailability.IsThemeAvailable(themesRoot, theme.ThemeKey))
        {
            return null;
        }

        var manifest = await _themeManifest.LoadAsync(theme.ThemeKey, theme.PreviewImageUrl);
        return new ThemeManifestDto(theme.Id, theme.ThemeName, theme.ThemeKey, theme.PreviewImageUrl, manifest);
    }
}
