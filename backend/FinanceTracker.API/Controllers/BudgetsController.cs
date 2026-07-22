using System.Security.Claims;
using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.API.Controllers;

[Authorize]
[ApiController]
[Route("api/budgets")]
public class BudgetsController(IBudgetService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetStatus(
        [FromQuery] int month = 0, [FromQuery] int year = 0)
    {
        var now = DateTime.UtcNow;
        return Ok(await service.GetStatusAsync(UserId, month == 0 ? now.Month : month, year == 0 ? now.Year : year));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateBudgetRequest request)
    {
        var result = await service.CreateAsync(UserId, request);
        return CreatedAtAction(nameof(GetStatus), result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await service.DeleteAsync(UserId, id);
        return NoContent();
    }
}
