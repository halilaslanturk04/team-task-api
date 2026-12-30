using Microsoft.AspNetCore.Mvc;
using TeamTaskApi.Services;

namespace TeamTaskApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly ReportService _service;

    public ReportsController(ReportService service)
    {
        _service = service;
    }

    [HttpGet("workload")]
    public async Task<IActionResult> GetWorkload()
    {
        return Ok(await _service.GetWorkloadAsync());
    }
}
