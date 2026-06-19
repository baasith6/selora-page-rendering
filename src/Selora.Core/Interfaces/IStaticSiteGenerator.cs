using Selora.Core.DTOs;

namespace Selora.Core.Interfaces;

public interface IStaticSiteGenerator
{
    Task<SiteGenerationResult> GenerateAsync(Guid shopId, SiteGenerationOptions options, CancellationToken cancellationToken = default);
}
