using System.Text.Json;
using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Selora.Api.Extensions;
using Selora.Core.Entities;
using Selora.Infrastructure;
using Selora.Infrastructure.Configuration;
using Selora.Infrastructure.Data;
using Selora.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<SeloraDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"];
    options.AddPolicy("AdminCors", policy =>
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AdminCors");

var mediaSettings = app.Services.GetRequiredService<IOptions<MediaStorageSettings>>().Value;
var uploadPath = Path.GetFullPath(mediaSettings.UploadPath);
Directory.CreateDirectory(uploadPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadPath),
    RequestPath = "/uploads"
});

var siteSettings = app.Services.GetRequiredService<IOptions<SiteGeneratorSettings>>().Value;
var themesPath = Path.GetFullPath(siteSettings.ThemesPath);
if (Directory.Exists(themesPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(themesPath),
        RequestPath = "/themes"
    });
}

var buildsPath = Path.GetFullPath(siteSettings.OutputPath);
Directory.CreateDirectory(buildsPath);
var previewFileProvider = new PhysicalFileProvider(buildsPath);
app.UseDefaultFiles(new DefaultFilesOptions
{
    FileProvider = previewFileProvider,
    RequestPath = "/preview",
    DefaultFileNames = ["index.html"]
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = previewFileProvider,
    RequestPath = "/preview"
});

var draftBuildsPath = Path.Combine(buildsPath, siteSettings.DraftOutputSubfolder);
Directory.CreateDirectory(draftBuildsPath);
var draftFileProvider = new PhysicalFileProvider(draftBuildsPath);
app.UseDefaultFiles(new DefaultFilesOptions
{
    FileProvider = draftFileProvider,
    RequestPath = "/preview-draft",
    DefaultFileNames = ["index.html"]
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = draftFileProvider,
    RequestPath = "/preview-draft"
});

app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new HangfireAuthorizationFilter()]
});

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.InitializeDatabaseAsync();
}

app.Run();
