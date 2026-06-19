using Selora.Core.Constants;
using Selora.Core.DTOs;

namespace Selora.Core.Interfaces;

public interface IPlatformSettingsService
{
    Task<PlatformSettingsDto> GetAsync(CancellationToken cancellationToken = default);
}
