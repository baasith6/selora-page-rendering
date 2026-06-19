namespace Selora.Core.DTOs;

public enum SiteOutputTarget
{
    Local = 0,
    R2 = 1
}

public record SiteGenerationOptions(
    SiteOutputTarget Target = SiteOutputTarget.Local,
    string? BaseUrl = null,
    bool IsPreview = true,
    bool IsDraft = false);

public record SiteGenerationResult(
    Guid ShopId,
    string ShopSlug,
    string OutputPath,
    string PreviewUrl,
    IReadOnlyList<string> GeneratedFiles,
    DateTime GeneratedAt);
