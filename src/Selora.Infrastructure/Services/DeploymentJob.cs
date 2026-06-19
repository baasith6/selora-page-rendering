namespace Selora.Infrastructure.Services;

public enum DeploymentJobType
{
    GeneratePreview,
    Publish,
    Rollback
}

public record DeploymentJob(Guid DeploymentId, DeploymentJobType JobType);
