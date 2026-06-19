namespace Selora.Infrastructure.Services;

/// <summary>Hangfire entry point for deployment jobs.</summary>
public class DeploymentJobRunner
{
    private readonly DeploymentJobHandler _handler;

    public DeploymentJobRunner(DeploymentJobHandler handler)
    {
        _handler = handler;
    }

    public Task ExecuteAsync(Guid deploymentId, DeploymentJobType jobType) =>
        _handler.ProcessAsync(new DeploymentJob(deploymentId, jobType));
}
