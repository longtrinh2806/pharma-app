using Microsoft.AspNetCore.Mvc;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(ILogger<HealthController> logger) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        logger.LogInformation("Health check endpoint called");
        
        var response = new
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Service = "Pharma Identity Service",
            Version = "1.0.0",
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
        };
        

        return Ok(response);
    }

    [HttpGet("ready")]
    public IActionResult Ready()
    {
        logger.LogInformation("Readiness check endpoint called");
        
        var response = new
        {
            Status = "Ready",
            Timestamp = DateTime.UtcNow,
            Service = "Pharma Identity Service"
        };

        return Ok(response);
    }

    [HttpGet("live")]
    public IActionResult Live()
    {
        logger.LogInformation("Liveness check endpoint called");
        
        var response = new
        {
            Status = "Live",
            Timestamp = DateTime.UtcNow,
            Service = "Pharma Identity Service"
        };

        return Ok(response);
    }
}
