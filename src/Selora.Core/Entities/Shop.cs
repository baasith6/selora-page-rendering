using Selora.Core.Enums;

namespace Selora.Core.Entities;

public class Shop
{
    public Guid Id { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public Guid ThemeId { get; set; }
    public Theme Theme { get; set; } = null!;
    public string? LogoUrl { get; set; }
    public string? BannerImageUrl { get; set; }
    public string? Phone { get; set; }
    public string? WhatsappNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TikTokUrl { get; set; }
    public string? Description { get; set; }
    public string? OpeningHoursJson { get; set; }
    public string? WhatsappMessageTemplate { get; set; }
    public string? BrandingJson { get; set; }
    public ShopStatus Status { get; set; } = ShopStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Page> Pages { get; set; } = [];
    public ICollection<Product> Products { get; set; } = [];
    public ICollection<MediaFile> MediaFiles { get; set; } = [];
    public ICollection<Deployment> Deployments { get; set; } = [];
}
