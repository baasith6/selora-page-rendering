namespace Selora.Infrastructure.Configuration;

public class SiteGeneratorSettings
{
    public const string SectionName = "SiteGenerator";

    /// <summary>Root folder containing themes/ (relative to content root or absolute).</summary>
    public string ThemesPath { get; set; } = "themes";

    /// <summary>Local output folder for generated static sites.</summary>
    public string OutputPath { get; set; } = "builds";

    /// <summary>Public URL prefix for locally served previews, e.g. http://localhost:5253/preview</summary>
    public string PreviewBaseUrl { get; set; } = "http://localhost:5253/preview";

    /// <summary>Public URL prefix for draft previews, e.g. http://localhost:5253/preview-draft</summary>
    public string PreviewDraftBaseUrl { get; set; } = "http://localhost:5253/preview-draft";

    /// <summary>Subfolder under OutputPath for draft previews.</summary>
    public string DraftOutputSubfolder { get; set; } = "_drafts";

    /// <summary>Platform domain for live URLs, e.g. yourplatform.com</summary>
    public string PlatformDomain { get; set; } = "yourplatform.com";
}

public class R2StorageSettings
{
    public const string SectionName = "R2Storage";

    public bool Enabled { get; set; }
    public string AccountId { get; set; } = string.Empty;
    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string BucketName { get; set; } = string.Empty;
    public string PublicBaseUrl { get; set; } = string.Empty;
}
