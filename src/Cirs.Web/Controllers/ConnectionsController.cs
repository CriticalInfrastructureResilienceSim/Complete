using System.Security.Claims;
using Cirs.Web.Extensions;
using Cirs.Web.Models;
using Cirs.Web.Services;
using Cirs.Web.Validators;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cirs.Web.Controllers;

[Authorize]
public class ConnectionsController : Controller
{
    private readonly ConnectionService _connections;
    private readonly WorkspaceService _workspaces;
    private readonly IAppLogger _logger;

    public ConnectionsController(ConnectionService connections, WorkspaceService workspaces, IAppLogger logger)
    {
        _connections = connections;
        _workspaces = workspaces;
        _logger = logger;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index(int workspaceId)
    {
        var role = await _workspaces.RoleAsync(workspaceId, UserId);
        if (role == null) return NotFound();
        return View(await _connections.PageAsync(workspaceId, role != WorkspaceRoles.Viewer));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> AddDependency(int workspaceId, Dependency input) =>
        Change(workspaceId, "Dependency", "Create", () => _connections.AddDependencyAsync(workspaceId, input));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateDependency(int workspaceId, int itemId, int amount, bool isActive) =>
        Change(workspaceId, "Dependency", "Update",
            () => _connections.UpdateDependencyAsync(workspaceId, itemId, amount, isActive));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteDependency(int workspaceId, int itemId) =>
        Change(workspaceId, "Dependency", "Delete", async () =>
        {
            await _connections.DeleteDependencyAsync(workspaceId, itemId);
            return new FormValidationResult();
        });

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> AddLink(int workspaceId, PhysicalLink input) =>
        Change(workspaceId, "PhysicalLink", "Create", () => _connections.AddLinkAsync(workspaceId, input));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateLink(int workspaceId, int itemId, int distance, int repairCost, bool isOpen) =>
        Change(workspaceId, "PhysicalLink", "Update",
            () => _connections.UpdateLinkAsync(workspaceId, itemId, distance, repairCost, isOpen));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteLink(int workspaceId, int itemId) =>
        Change(workspaceId, "PhysicalLink", "Delete", async () =>
        {
            await _connections.DeleteLinkAsync(workspaceId, itemId);
            return new FormValidationResult();
        });

    // Every change follows the same steps: check the role, run it, log it, show the page.
    private async Task<IActionResult> Change(int workspaceId, string entity, string action,
        Func<Task<FormValidationResult>> work)
    {
        var role = await _workspaces.RoleAsync(workspaceId, UserId);
        if (role is not (WorkspaceRoles.Owner or WorkspaceRoles.Editor)) return NotFound();

        var result = ModelState.IsValid ? await work() : null;
        if (result == null || !result.IsValid)
        {
            if (result == null) ModelState.AddModelError("", "Fill in every number box with a whole number.");
            else ModelState.AddValidationResult(result);
            _logger.ValidationFailed(entity, result?.AllMessages() ?? new[] { "Invalid number" });
            return View(nameof(Index), await _connections.PageAsync(workspaceId, true));
        }

        _logger.CrudAction(entity, action, workspaceId, User.Identity?.Name ?? "unknown");
        return RedirectToAction(nameof(Index), new { workspaceId });
    }
}
