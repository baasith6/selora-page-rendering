using Selora.Core.DTOs;

namespace Selora.Core.Interfaces;

public interface IDeploymentService
{
    Task<DeploymentDto> StartPreviewGenerationAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeploymentDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<DeploymentDto?> GetByIdAsync(Guid deploymentId, CancellationToken cancellationToken = default);
    Task<PreviewUrlResponse> GetPreviewUrlAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<DeploymentDto?> ApproveAsync(Guid shopId, Guid deploymentId, CancellationToken cancellationToken = default);
    Task<DeploymentDto?> PublishAsync(Guid shopId, Guid deploymentId, CancellationToken cancellationToken = default);
    Task<DeploymentDto?> RollbackAsync(Guid shopId, Guid deploymentId, CancellationToken cancellationToken = default);
}
