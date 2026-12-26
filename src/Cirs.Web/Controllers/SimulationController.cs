using System.Security.Claims;
using Cirs.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cirs.Web.Controllers;

// Anyone who can see a workspace can run tests on it, because nothing gets changed.
[Authorize]
public class SimulationController : Controller
{
    private readonly SimulationService _simulation;
    private readonly WorkspaceService _workspaces;

    public SimulationController(SimulationService simulation, WorkspaceService workspaces)
    {
        _simulation = simulation;
        _workspaces = workspaces;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int workspaceId, [FromQuery] int[] off)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (await _workspaces.RoleAsync(workspaceId, userId) == null) return NotFound();
        return View(await _simulation.RunAsync(workspaceId, off));
    }
}
