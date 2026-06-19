using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Selora.Core.Constants;
using Selora.Core.Entities;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Services;

namespace Selora.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<AdminBootstrapSettings>(configuration.GetSection(AdminBootstrapSettings.SectionName));

        services.AddDbContext<SeloraDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IThemeService, ThemeService>();
        services.AddScoped<IPlatformSettingsService, PlatformSettingsService>();
        services.AddScoped<IPageService, PageService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductCategoryService, ProductCategoryService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<BlockRegistryService>();
        services.AddScoped<CssSanitizerService>();
        services.AddScoped<ThemeManifestService>();
        services.AddScoped<IBrandingService, BrandingService>();
        services.AddSingleton<IHtmlSanitizerService, HtmlSanitizerService>();
        services.AddScoped<ShopSiteModelBuilder>();
        services.AddScoped<IStaticSiteGenerator, StaticSiteGeneratorService>();
        services.AddScoped<R2StaticSiteStorage>();
        services.AddScoped<DeploymentJobHandler>();
        services.AddScoped<DeploymentJobRunner>();
        services.AddScoped<IDeploymentService, DeploymentService>();

        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        var emailSettings = configuration.GetSection(EmailSettings.SectionName).Get<EmailSettings>();
        if (emailSettings?.Enabled == true)
        {
            services.AddScoped<IEmailNotifier, SmtpEmailNotifier>();
        }
        else
        {
            services.AddScoped<IEmailNotifier, NullEmailNotifier>();
        }

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options =>
                options.UseNpgsqlConnection(configuration.GetConnectionString("DefaultConnection"))));
        services.AddHangfireServer();

        services.Configure<MediaStorageSettings>(configuration.GetSection(MediaStorageSettings.SectionName));
        services.Configure<SiteGeneratorSettings>(configuration.GetSection(SiteGeneratorSettings.SectionName));
        services.Configure<R2StorageSettings>(configuration.GetSection(R2StorageSettings.SectionName));

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SeloraDbContext>();
        await context.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(scope.ServiceProvider);
    }
}

internal static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<SeloraDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var bootstrap = services.GetRequiredService<IOptions<AdminBootstrapSettings>>().Value;

        if (!await context.Themes.AnyAsync())
        {
            context.Themes.AddRange(
                new Theme { Id = Guid.NewGuid(), ThemeName = "Modern Retail", ThemeKey = "modern-retail", PreviewImageUrl = "/themes/modern-retail/preview.svg" },
                new Theme { Id = Guid.NewGuid(), ThemeName = "Minimal Shop", ThemeKey = "minimal-shop", PreviewImageUrl = "/themes/minimal-shop/preview.svg" },
                new Theme { Id = Guid.NewGuid(), ThemeName = "Premium Fashion", ThemeKey = "premium-fashion", PreviewImageUrl = "/themes/premium-fashion/preview.svg" }
            );
            await context.SaveChangesAsync();
        }
        else
        {
            var themes = await context.Themes.ToListAsync();
            foreach (var theme in themes)
            {
                theme.PreviewImageUrl = $"/themes/{theme.ThemeKey}/preview.svg";
            }

            await context.SaveChangesAsync();
        }

        if (!await context.PlatformSettings.AnyAsync(s => s.Key == PlatformSettingKeys.AnalyticsScriptUrl))
        {
            context.PlatformSettings.Add(new PlatformSetting
            {
                Key = PlatformSettingKeys.AnalyticsScriptUrl,
                Value = string.Empty
            });
            await context.SaveChangesAsync();
        }

        if (!await context.PlatformSettings.AnyAsync())
        {
            context.PlatformSettings.AddRange(
                new PlatformSetting { Key = PlatformSettingKeys.PlatformDomain, Value = "yourplatform.com" },
                new PlatformSetting { Key = PlatformSettingKeys.PreviewBasePath, Value = "/preview" },
                new PlatformSetting { Key = PlatformSettingKeys.MaxUploadSizeMb, Value = "5" },
                new PlatformSetting { Key = PlatformSettingKeys.AnalyticsScriptUrl, Value = "" }
            );
            await context.SaveChangesAsync();
        }

        if (!string.IsNullOrWhiteSpace(bootstrap.Email) &&
            !string.IsNullOrWhiteSpace(bootstrap.Password) &&
            await userManager.FindByEmailAsync(bootstrap.Email) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = bootstrap.Email,
                Email = bootstrap.Email,
                DisplayName = "Admin",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, bootstrap.Password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
    }
}
