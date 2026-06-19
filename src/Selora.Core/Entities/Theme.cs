namespace Selora.Core.Entities;

public class Theme
{
    public Guid Id { get; set; }
    public string ThemeName { get; set; } = string.Empty;
    public string ThemeKey { get; set; } = string.Empty;
    public string? PreviewImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Shop> Shops { get; set; } = [];
}
