using Selora.Core.Enums;

namespace Selora.Core.Entities;

public class Page
{
    public Guid Id { get; set; }
    public Guid ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public PageType PageType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string ContentJson { get; set; } = "{}";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
