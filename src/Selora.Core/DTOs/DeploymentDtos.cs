using Selora.Core.Enums;

namespace Selora.Core.DTOs;

public record DeploymentDto(
    Guid Id,
    Guid ShopId,
    int Version,
    DeploymentStatus Status,
    string? PreviewUrl,
    string? LiveUrl,
    string? StoragePath,
    string? ErrorMessage,
    DateTime CreatedAt,
    DateTime? CompletedAt);

public record PreviewUrlResponse(string? PreviewUrl, DeploymentStatus? Status);
