using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[ApiController]
[Route("api/job")]
public class JobController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok("Hello from Job API!");
}