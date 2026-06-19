namespace Selora.Core.DTOs;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token, string Email, string? DisplayName, DateTime ExpiresAt);

public record DashboardStatsResponse(
    int TotalShops,
    int DraftShops,
    int PreviewReadyShops,
    int LiveShops,
    int FailedDeployments,
    int RecentlyUpdatedShops);

public record ApiErrorResponse(string Message, string? Detail = null);
