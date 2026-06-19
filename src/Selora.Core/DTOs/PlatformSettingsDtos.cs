namespace Selora.Core.DTOs;

public record PlatformSettingsDto(
    string PlatformDomain,
    string PreviewBasePath,
    int MaxUploadSizeMb);
