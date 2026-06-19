namespace Selora.Infrastructure.Configuration;

public class MediaStorageSettings
{
    public const string SectionName = "MediaStorage";

    public string UploadPath { get; set; } = "uploads";
    public string PublicBaseUrl { get; set; } = "/uploads";
    public int MaxUploadSizeMb { get; set; } = 5;
    public int MaxImageWidth { get; set; } = 1920;
    public int ThumbnailWidth { get; set; } = 400;
}
