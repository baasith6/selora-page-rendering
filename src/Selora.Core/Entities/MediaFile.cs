using Selora.Core.Enums;

namespace Selora.Core.Entities;

public class MediaFile
{
    public Guid Id { get; set; }
    public Guid? ShopId { get; set; }
    public Shop? Shop { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public MediaUsageType UsageType { get; set; } = MediaUsageType.General;
    public string? AltText { get; set; }
    public string? ThumbnailPath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
