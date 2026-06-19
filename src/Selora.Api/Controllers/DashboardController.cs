using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Selora.Core.DTOs;
using Selora.Core.Enums;
using Selora.Infrastructure.Data;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly SeloraDbContext _db;

    public DashboardController(SeloraDbContext db)
    {
        _db = db;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStatsResponse>> GetStats()
    {
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        var stats = new DashboardStatsResponse(
            TotalShops: await _db.Shops.CountAsync(),
            DraftShops: await _db.Shops.CountAsync(s => s.Status == ShopStatus.Draft),
            PreviewReadyShops: await _db.Shops.CountAsync(s => s.Status == ShopStatus.PreviewReady),
            LiveShops: await _db.Shops.CountAsync(s => s.Status == ShopStatus.Live),
            FailedDeployments: await _db.Deployments.CountAsync(d => d.Status == DeploymentStatus.Failed),
            RecentlyUpdatedShops: await _db.Shops.CountAsync(s => s.UpdatedAt >= weekAgo));

        return Ok(stats);
    }
}
