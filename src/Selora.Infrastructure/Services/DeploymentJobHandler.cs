using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Selora.Core.DTOs;
using Selora.Core.Enums;
using Selora.Core.Interfaces;
using Selora.Core.Models.SiteGeneration;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;

namespace Selora.Infrastructure.Services;

public class DeploymentJobHandler
{
    private readonly SeloraDbContext _db;
    private readonly IStaticSiteGenerator _generator;
    private readonly R2StaticSiteStorage _r2;
    private readonly SiteGeneratorSettings _settings;
    private readonly R2StorageSettings _r2Settings;
    private readonly IEmailNotifier _emailNotifier;
    private readonly ILogger<DeploymentJobHandler> _logger;

    public DeploymentJobHandler(
        SeloraDbContext db,
        IStaticSiteGenerator generator,
        R2StaticSiteStorage r2,
        IOptions<SiteGeneratorSettings> settings,
        IOptions<R2StorageSettings> r2Settings,
        IEmailNotifier emailNotifier,
        ILogger<DeploymentJobHandler> logger)
    {
        _db = db;
        _generator = generator;
        _r2 = r2;
        _settings = settings.Value;
        _r2Settings = r2Settings.Value;
        _emailNotifier = emailNotifier;
        _logger = logger;
    }

    public async Task ProcessAsync(DeploymentJob job, CancellationToken cancellationToken = default)
    {
        var deployment = await _db.Deployments
            .Include(d => d.Shop)
            .FirstOrDefaultAsync(d => d.Id == job.DeploymentId, cancellationToken);

        if (deployment is null)
        {
            _logger.LogWarning("Deployment {DeploymentId} not found.", job.DeploymentId);
            return;
        }

        try
        {
            switch (job.JobType)
            {
                case DeploymentJobType.GeneratePreview:
                    await RunPreviewGenerationAsync(deployment, cancellationToken);
                    break;
                case DeploymentJobType.Publish:
                    await RunPublishAsync(deployment, cancellationToken);
                    break;
                case DeploymentJobType.Rollback:
                    await RunRollbackAsync(deployment, cancellationToken);
                    break;
            }
        }
        catch (Exception ex)
        {
            await MarkFailedAsync(deployment, ex.Message, cancellationToken);
            throw;
        }
    }

    private async Task RunPreviewGenerationAsync(Core.Entities.Deployment deployment, CancellationToken cancellationToken)
    {
        var target = _r2.IsEnabled ? SiteOutputTarget.R2 : SiteOutputTarget.Local;
        var result = await _generator.GenerateAsync(
            deployment.ShopId,
            new SiteGenerationOptions(target, IsPreview: true),
            cancellationToken);

        deployment.Status = DeploymentStatus.PreviewReady;
        deployment.PreviewUrl = result.PreviewUrl;
        deployment.StoragePath = result.OutputPath;
        deployment.CompletedAt = DateTime.UtcNow;
        deployment.ErrorMessage = null;

        deployment.Shop.Status = ShopStatus.PreviewReady;
        deployment.Shop.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task RunPublishAsync(Core.Entities.Deployment deployment, CancellationToken cancellationToken)
    {
        var liveUrl = $"https://{deployment.Shop.Slug}.{_settings.PlatformDomain}";

        if (_r2.IsEnabled)
        {
            var liveResult = await _generator.GenerateAsync(
                deployment.ShopId,
                new SiteGenerationOptions(SiteOutputTarget.R2, BaseUrl: liveUrl, IsPreview: false),
                cancellationToken);

            if (!string.IsNullOrEmpty(liveResult.OutputPath) && Directory.Exists(liveResult.OutputPath))
            {
                await _r2.UploadDirectoryAsync(
                    liveResult.OutputPath,
                    $"sites/{deployment.Shop.Slug}/versions/{deployment.Version}",
                    cancellationToken);
                await _r2.UploadDirectoryAsync(
                    liveResult.OutputPath,
                    $"sites/{deployment.Shop.Slug}/current",
                    cancellationToken);

                var versionDir = SiteVersionStorage.GetVersionDirectory(_settings.OutputPath, deployment.Shop.Slug, deployment.Version);
                SiteVersionStorage.SaveVersionSnapshot(liveResult.OutputPath, versionDir);
            }

            if (!string.IsNullOrWhiteSpace(_r2Settings.PublicBaseUrl))
            {
                liveUrl = $"{_r2Settings.PublicBaseUrl.TrimEnd('/')}/{deployment.Shop.Slug}/";
            }
        }
        else
        {
            var liveResult = await _generator.GenerateAsync(
                deployment.ShopId,
                new SiteGenerationOptions(SiteOutputTarget.Local, BaseUrl: liveUrl, IsPreview: false),
                cancellationToken);

            if (!string.IsNullOrEmpty(liveResult.OutputPath) && Directory.Exists(liveResult.OutputPath))
            {
                var versionDir = SiteVersionStorage.GetVersionDirectory(_settings.OutputPath, deployment.Shop.Slug, deployment.Version);
                SiteVersionStorage.SaveVersionSnapshot(liveResult.OutputPath, versionDir);
            }
        }

        await MarkPreviousLiveAsRolledBackAsync(deployment, cancellationToken);

        deployment.Status = DeploymentStatus.Live;
        deployment.LiveUrl = liveUrl;
        deployment.CompletedAt = DateTime.UtcNow;
        deployment.ErrorMessage = null;

        deployment.Shop.Status = ShopStatus.Live;
        deployment.Shop.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task RunRollbackAsync(Core.Entities.Deployment targetDeployment, CancellationToken cancellationToken)
    {
        var slug = targetDeployment.Shop.Slug;
        var liveUrl = targetDeployment.LiveUrl
            ?? $"https://{slug}.{_settings.PlatformDomain}";

        if (_r2.IsEnabled)
        {
            await _r2.CopyPrefixAsync(
                $"sites/{slug}/versions/{targetDeployment.Version}",
                $"sites/{slug}/current",
                cancellationToken);
        }
        else
        {
            var liveDir = Path.Combine(Path.GetFullPath(_settings.OutputPath), slug);
            var versionDir = SiteVersionStorage.GetVersionDirectory(_settings.OutputPath, slug, targetDeployment.Version);
            SiteVersionStorage.CopyDirectory(versionDir, liveDir);
        }

        await MarkPreviousLiveAsRolledBackAsync(targetDeployment, cancellationToken);

        targetDeployment.Status = DeploymentStatus.Live;
        targetDeployment.LiveUrl = liveUrl;
        targetDeployment.CompletedAt = DateTime.UtcNow;
        targetDeployment.ErrorMessage = null;

        targetDeployment.Shop.Status = ShopStatus.Live;
        targetDeployment.Shop.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Rolled back shop {Slug} to v{Version}", slug, targetDeployment.Version);
    }

    private async Task MarkPreviousLiveAsRolledBackAsync(Core.Entities.Deployment except, CancellationToken cancellationToken)
    {
        var previousLive = await _db.Deployments
            .Where(d => d.ShopId == except.ShopId && d.Status == DeploymentStatus.Live && d.Id != except.Id)
            .ToListAsync(cancellationToken);

        foreach (var prev in previousLive)
        {
            prev.Status = DeploymentStatus.RolledBack;
        }
    }

    private async Task MarkFailedAsync(Core.Entities.Deployment deployment, string message, CancellationToken cancellationToken)
    {
        deployment.Status = DeploymentStatus.Failed;
        deployment.ErrorMessage = message;
        deployment.CompletedAt = DateTime.UtcNow;
        deployment.Shop.Status = ShopStatus.Failed;
        deployment.Shop.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _emailNotifier.SendDeploymentFailureAsync(
            deployment.Shop.ShopName,
            deployment.Shop.Slug,
            deployment.Version,
            message,
            cancellationToken);
    }
}
