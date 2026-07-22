using System.Security.Claims;
using FinanceTracker.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.API.Controllers;

[Authorize]
[ApiController]
[Route("api/dashboard")]
public class DashboardController(IDashboardService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] int month = 0, [FromQuery] int year = 0)
    {
        var now = DateTime.UtcNow;
        return Ok(await service.GetSummaryAsync(UserId, month == 0 ? now.Month : month, year == 0 ? now.Year : year));
    }
}
