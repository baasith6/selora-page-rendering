using Microsoft.AspNetCore.Mvc;

namespace Selora.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "healthy", service = "Selora.Api" });
}
