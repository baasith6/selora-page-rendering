using Selora.Core.Interfaces;

namespace Selora.Infrastructure.Services;

public class NullEmailNotifier : IEmailNotifier
{
    public Task SendDeploymentFailureAsync(
        string shopName,
        string shopSlug,
        int version,
        string errorMessage,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
