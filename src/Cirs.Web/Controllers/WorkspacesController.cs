using System.Security.Claims;
using Cirs.Web.Extensions;
using Cirs.Web.Models;
using Cirs.Web.Services;
using Cirs.Web.Validators;
using Cirs.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cirs.Web.Controllers;

[Authorize]
public class WorkspacesController : Controller
{
    private readonly WorkspaceService _workspaces;
    private readonly FacilityValidator _validator;
    private readonly IAppLogger _logger;

    public WorkspacesController(WorkspaceService workspaces, FacilityValidator validator, IAppLogger logger)
    {
        _workspaces = workspaces;
        _validator = validator;
        _logger = logger;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string UserName => User.Identity?.Name ?? "unknown";

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _workspaces.ListAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? name)
    {
        var result = _validator.ValidateWorkspaceName(name);
        if (!result.IsValid)
        {
            ModelState.AddValidationResult(result);
            _logger.ValidationFailed("Workspace", result.AllMessages());
            return View(nameof(Index), await _workspaces.ListAsync(UserId));
        }

        var id = await _workspaces.CreateAsync(name!, UserId);
        _logger.CrudAction("Workspace", "Create", id, UserName);
        return RedirectToAction("Index", "Editor", new { workspaceId = id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var role = await _workspaces.RoleAsync(id, UserId);
        if (role == null) return NotFound();
        return View(await _workspaces.PageAsync(id, role));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _workspaces.RoleAsync(id, UserId) != WorkspaceRoles.Owner) return NotFound();
        await _workspaces.DeleteAsync(id);
        _logger.CrudAction("Workspace", "Delete", id, UserName);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Facility(int workspaceId, int id = 0)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        var form = await _workspaces.FormAsync(workspaceId, id);
        if (form == null) return NotFound();
        return View(await _workspaces.FacilityPageAsync(workspaceId, form));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Facility(int workspaceId, [Bind(Prefix = "Form")] FacilityForm form)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        var action = form.Id == 0 ? "Create" : "Update";

        // ModelState is already invalid here if a number box held something that is not a number.
        var result = ModelState.IsValid ? await _workspaces.SaveAsync(workspaceId, form) : null;
        if (result == null || !result.IsValid)
        {
            if (result != null)
            {
                // The inputs are named "Form.Name" and so on, so errors need the same prefix to show beside them.
                foreach (var (field, messages) in result.Errors)
                    foreach (var message in messages)
                        ModelState.AddModelError(field.Length == 0 ? "" : "Form." + field, message);
                _logger.ValidationFailed("Facility", result.AllMessages());
            }
            return View(await _workspaces.FacilityPageAsync(workspaceId, form));
        }

        _logger.CrudAction("Facility", action, form.Id, UserName);
        TempData["Success"] = "Facility saved.";
        return RedirectToAction(nameof(Details), new { id = workspaceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFacility(int workspaceId, int id)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        await _workspaces.DeleteFacilityAsync(workspaceId, id);
        _logger.CrudAction("Facility", "Delete", id, UserName);
        return RedirectToAction(nameof(Details), new { id = workspaceId });
    }

    private async Task<bool> CanEdit(int workspaceId)
    {
        var role = await _workspaces.RoleAsync(workspaceId, UserId);
        return role is WorkspaceRoles.Owner or WorkspaceRoles.Editor;
    }
}
