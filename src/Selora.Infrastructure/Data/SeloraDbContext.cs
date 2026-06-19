using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Selora.Core.Entities;

namespace Selora.Infrastructure.Data;

public class SeloraDbContext : IdentityDbContext<ApplicationUser>
{
    public SeloraDbContext(DbContextOptions<SeloraDbContext> options) : base(options)
    {
    }

    public DbSet<Theme> Themes => Set<Theme>();
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<Page> Pages => Set<Page>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
    public DbSet<Deployment> Deployments => Set<Deployment>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Theme>(entity =>
        {
            entity.HasIndex(e => e.ThemeKey).IsUnique();
            entity.Property(e => e.ThemeName).HasMaxLength(100);
            entity.Property(e => e.ThemeKey).HasMaxLength(50);
        });

        builder.Entity<Shop>(entity =>
        {
            entity.HasIndex(e => e.Slug).IsUnique();
            entity.Property(e => e.ShopName).HasMaxLength(200);
            entity.Property(e => e.Slug).HasMaxLength(50);
            entity.HasOne(e => e.Theme).WithMany(t => t.Shops).HasForeignKey(e => e.ThemeId);
        });

        builder.Entity<Page>(entity =>
        {
            entity.HasIndex(e => new { e.ShopId, e.Slug }).IsUnique();
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.Slug).HasMaxLength(100);
            entity.HasOne(e => e.Shop).WithMany(s => s.Pages).HasForeignKey(e => e.ShopId);
        });

        builder.Entity<Product>(entity =>
        {
            entity.HasIndex(e => new { e.ShopId, e.Slug }).IsUnique();
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Slug).HasMaxLength(100);
            entity.Property(e => e.Price).HasPrecision(18, 2);
            entity.HasOne(e => e.Shop).WithMany(s => s.Products).HasForeignKey(e => e.ShopId);
            entity.HasOne(e => e.ProductCategory).WithMany().HasForeignKey(e => e.ProductCategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProductCategory>(entity =>
        {
            entity.HasIndex(e => new { e.ShopId, e.Slug }).IsUnique();
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Slug).HasMaxLength(100);
            entity.HasOne(e => e.Shop).WithMany().HasForeignKey(e => e.ShopId);
        });

        builder.Entity<MediaFile>(entity =>
        {
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.StoragePath).HasMaxLength(500);
            entity.HasOne(e => e.Shop).WithMany(s => s.MediaFiles).HasForeignKey(e => e.ShopId);
        });

        builder.Entity<Deployment>(entity =>
        {
            entity.HasIndex(e => new { e.ShopId, e.Version }).IsUnique();
            entity.HasOne(e => e.Shop).WithMany(s => s.Deployments).HasForeignKey(e => e.ShopId);
        });

        builder.Entity<PlatformSetting>(entity =>
        {
            entity.HasIndex(e => e.Key).IsUnique();
            entity.Property(e => e.Key).HasMaxLength(100);
        });
    }
}
