namespace Selora.Core.Entities;

public class ApplicationUser : Microsoft.AspNetCore.Identity.IdentityUser
{
    public string? DisplayName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
