namespace Selora.Core.Interfaces;

public interface IEmailNotifier
{
    Task SendDeploymentFailureAsync(
        string shopName,
        string shopSlug,
        int version,
        string errorMessage,
        CancellationToken cancellationToken = default);
}
