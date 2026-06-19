using Selora.Core.Enums;

namespace Selora.Core.Entities;

public class Deployment
{
    public Guid Id { get; set; }
    public Guid ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public int Version { get; set; }
    public DeploymentStatus Status { get; set; }
    public string? PreviewUrl { get; set; }
    public string? LiveUrl { get; set; }
    public string? StoragePath { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
