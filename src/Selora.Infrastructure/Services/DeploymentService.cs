using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Selora.Core.DTOs;
using Selora.Core.Entities;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class DeploymentService : IDeploymentService
{
    private readonly SeloraDbContext _db;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly ILogger<DeploymentService> _logger;

    public DeploymentService(
        SeloraDbContext db,
        IBackgroundJobClient backgroundJobs,
        ILogger<DeploymentService> logger)
    {
        _db = db;
        _backgroundJobs = backgroundJobs;
        _logger = logger;
    }

    private void EnqueueJob(Guid deploymentId, DeploymentJobType jobType) =>
        _backgroundJobs.Enqueue<DeploymentJobRunner>(r => r.ExecuteAsync(deploymentId, jobType));

    public async Task<DeploymentDto> StartPreviewGenerationAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        var shop = await _db.Shops.FirstOrDefaultAsync(s => s.Id == shopId, cancellationToken);
        if (shop is null)
        {
            throw new InvalidOperationException("Shop not found.");
        }

        if (await _db.Deployments.AnyAsync(
                d => d.ShopId == shopId && d.Status == DeploymentStatus.PreviewGenerating,
                cancellationToken))
        {
            throw new InvalidOperationException("A preview generation is already in progress.");
        }

        var version = await GetNextVersionAsync(shopId, cancellationToken);
        var deployment = new Deployment
        {
            Id = Guid.NewGuid(),
            ShopId = shopId,
            Version = version,
            Status = DeploymentStatus.PreviewGenerating,
            CreatedAt = DateTime.UtcNow
        };

        _db.Deployments.Add(deployment);
        shop.Status = ShopStatus.Draft;
        shop.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        EnqueueJob(deployment.Id, DeploymentJobType.GeneratePreview);
        _logger.LogInformation("Queued preview generation v{Version} for shop {ShopId}", version, shopId);

        return Map(deployment);
    }

    public async Task<IReadOnlyList<DeploymentDto>> GetByShopAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        var deployments = await _db.Deployments
            .AsNoTracking()
            .Where(d => d.ShopId == shopId)
            .OrderByDescending(d => d.Version)
            .ToListAsync(cancellationToken);

        return deployments.Select(Map).ToList();
    }

    public async Task<DeploymentDto?> GetByIdAsync(Guid deploymentId, CancellationToken cancellationToken = default)
    {
        var deployment = await _db.Deployments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == deploymentId, cancellationToken);
        return deployment is null ? null : Map(deployment);
    }

    public async Task<PreviewUrlResponse> GetPreviewUrlAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        var deployment = await _db.Deployments
            .AsNoTracking()
            .Where(d => d.ShopId == shopId)
            .Where(d => d.Status == DeploymentStatus.PreviewReady || d.Status == DeploymentStatus.Approved)
            .OrderByDescending(d => d.Version)
            .FirstOrDefaultAsync(cancellationToken);

        return new PreviewUrlResponse(deployment?.PreviewUrl, deployment?.Status);
    }

    public async Task<DeploymentDto?> ApproveAsync(Guid shopId, Guid deploymentId, CancellationToken cancellationToken = default)
    {
        var deployment = await _db.Deployments
            .FirstOrDefaultAsync(d => d.Id == deploymentId && d.ShopId == shopId, cancellationToken);

        if (deployment is null)
        {
            return null;
        }

        if (deployment.Status != DeploymentStatus.PreviewReady)
        {
            throw new InvalidOperationException("Only preview-ready deployments can be approved.");
        }

        deployment.Status = DeploymentStatus.Approved;
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Approved deployment {DeploymentId} v{Version}", deploymentId, deployment.Version);

        return Map(deployment);
    }

    public async Task<DeploymentDto?> PublishAsync(Guid shopId, Guid deploymentId, CancellationToken cancellationToken = default)
    {
        var deployment = await _db.Deployments
            .Include(d => d.Shop)
            .FirstOrDefaultAsync(d => d.Id == deploymentId && d.ShopId == shopId, cancellationToken);

        if (deployment is null)
        {
            return null;
        }

        if (deployment.Status != DeploymentStatus.Approved)
        {
            throw new InvalidOperationException("Only approved deployments can be published.");
        }

        if (await _db.Deployments.AnyAsync(
                d => d.ShopId == shopId && d.Status == DeploymentStatus.Deploying,
                cancellationToken))
        {
            throw new InvalidOperationException("A publish operation is already in progress.");
        }

        deployment.Status = DeploymentStatus.Deploying;
        deployment.Shop.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        EnqueueJob(deployment.Id, DeploymentJobType.Publish);
        _logger.LogInformation("Queued publish for deployment {DeploymentId} v{Version}", deploymentId, deployment.Version);

        return Map(deployment);
    }

    public async Task<DeploymentDto?> RollbackAsync(Guid shopId, Guid deploymentId, CancellationToken cancellationToken = default)
    {
        var deployment = await _db.Deployments
            .Include(d => d.Shop)
            .FirstOrDefaultAsync(d => d.Id == deploymentId && d.ShopId == shopId, cancellationToken);

        if (deployment is null)
        {
            return null;
        }

        if (deployment.Status != DeploymentStatus.Live && deployment.Status != DeploymentStatus.RolledBack)
        {
            throw new InvalidOperationException("Only previously published deployments can be rolled back to.");
        }

        var currentLive = await _db.Deployments
            .Where(d => d.ShopId == shopId && d.Status == DeploymentStatus.Live)
            .OrderByDescending(d => d.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (currentLive?.Id == deployment.Id)
        {
            throw new InvalidOperationException("This version is already the active live deployment.");
        }

        if (await _db.Deployments.AnyAsync(
                d => d.ShopId == shopId && d.Status == DeploymentStatus.Deploying,
                cancellationToken))
        {
            throw new InvalidOperationException("A deployment operation is already in progress.");
        }

        deployment.Status = DeploymentStatus.Deploying;
        deployment.Shop.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        EnqueueJob(deployment.Id, DeploymentJobType.Rollback);
        _logger.LogInformation("Queued rollback to deployment {DeploymentId} v{Version}", deploymentId, deployment.Version);

        return Map(deployment);
    }

    private async Task<int> GetNextVersionAsync(Guid shopId, CancellationToken cancellationToken)
    {
        var maxVersion = await _db.Deployments
            .Where(d => d.ShopId == shopId)
            .MaxAsync(d => (int?)d.Version, cancellationToken);
        return (maxVersion ?? 0) + 1;
    }

    internal static DeploymentDto Map(Deployment deployment) => new(
        deployment.Id,
        deployment.ShopId,
        deployment.Version,
        deployment.Status,
        deployment.PreviewUrl,
        deployment.LiveUrl,
        deployment.StoragePath,
        deployment.ErrorMessage,
        deployment.CreatedAt,
        deployment.CompletedAt);
}
