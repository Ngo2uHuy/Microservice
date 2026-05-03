using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OrderService.Api.Controllers;

[ApiController]
[Route("api/orders/health")]
public class HealthController : ControllerBase
{
    // Liveness/Readiness endpoint (keep simple for demos)
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Get() => Ok(new { status = "ok", service = "order" });
}

