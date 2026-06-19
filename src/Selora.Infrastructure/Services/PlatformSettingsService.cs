using Microsoft.EntityFrameworkCore;
using Selora.Core.Constants;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class PlatformSettingsService : IPlatformSettingsService
{
    private readonly SeloraDbContext _db;

    public PlatformSettingsService(SeloraDbContext db)
    {
        _db = db;
    }

    public async Task<PlatformSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _db.PlatformSettings
            .AsNoTracking()
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        return new PlatformSettingsDto(
            settings.GetValueOrDefault(PlatformSettingKeys.PlatformDomain, "yourplatform.com"),
            settings.GetValueOrDefault(PlatformSettingKeys.PreviewBasePath, "/preview"),
            int.TryParse(settings.GetValueOrDefault(PlatformSettingKeys.MaxUploadSizeMb, "5"), out var mb) ? mb : 5);
    }
}
