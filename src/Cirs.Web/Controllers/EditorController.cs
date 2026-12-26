using System.Security.Claims;
using Cirs.Web.Data;
using Cirs.Web.Models;
using Cirs.Web.Services;
using Cirs.Web.Validators;
using Cirs.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cirs.Web.Controllers;

// The drag and drop map. The page draws; every rule and calculation happens here in C#.
[Authorize, AutoValidateAntiforgeryToken]
public class EditorController : Controller
{
    private readonly AppDbContext _db;
    private readonly WorkspaceService _workspaces;
    private readonly ConnectionService _connections;
    private readonly SimulationService _simulation;

    public EditorController(AppDbContext db, WorkspaceService workspaces,
        ConnectionService connections, SimulationService simulation)
    {
        _db = db;
        _workspaces = workspaces;
        _connections = connections;
        _simulation = simulation;
    }

    private Task<string?> Role(int workspaceId) =>
        _workspaces.RoleAsync(workspaceId, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));

    private async Task<bool> CanEdit(int workspaceId) =>
        await Role(workspaceId) is WorkspaceRoles.Owner or WorkspaceRoles.Editor;

    public async Task<IActionResult> Index(int workspaceId) =>
        await Role(workspaceId) == null ? NotFound() : View(workspaceId);

    public async Task<IActionResult> Data(int workspaceId)
    {
        if (await Role(workspaceId) == null) return NotFound();

        var facilities = await _db.Facilities.Where(f => f.WorkspaceId == workspaceId).ToListAsync();
        var ids = facilities.Select(f => f.Id).ToList();
        var places = await _db.FacilityPositions.Where(p => ids.Contains(p.FacilityId)).ToListAsync();
        var links = await _db.Dependencies.Where(d => ids.Contains(d.SupplierId)).ToListAsync();
        var types = await _db.FacilityTypes
            .Where(t => t.WorkspaceId == null || t.WorkspaceId == workspaceId).ToListAsync();
        var services = await _db.Services
            .Where(s => s.WorkspaceId == null || s.WorkspaceId == workspaceId).ToListAsync();

        return Json(new
        {
            canEdit = await CanEdit(workspaceId),
            types,
            services,
            links,
            facilities = facilities.Select((f, i) =>
            {
                var place = places.FirstOrDefault(p => p.FacilityId == f.Id);
                // Facilities made on the old form pages have no position yet, so lay them out in rows.
                return new
                {
                    f.Id, f.Name, typeId = f.FacilityTypeId,
                    x = place?.X ?? 30 + i % 4 * 200, y = place?.Y ?? 30 + i / 4 * 110
                };
            })
        });
    }

    public async Task<IActionResult> Details(int workspaceId, int id)
    {
        if (await Role(workspaceId) == null) return NotFound();
        var form = await _workspaces.FormAsync(workspaceId, id);
        return form == null ? NotFound() : Json(form);
    }

    // A facility dropped from the palette gets a free name and the usual values for its type.
    [HttpPost]
    public async Task<IActionResult> Add(int workspaceId, int typeId, int x, int y)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        var type = await _db.FacilityTypes.FirstOrDefaultAsync(t => t.Id == typeId);
        var form = (await _workspaces.FormAsync(workspaceId, 0))!;
        form.FacilityTypeId = typeId;
        form.Town = "Town A";

        var number = 1;
        string name;
        do name = $"{type?.Name} {number++}";
        while (await _db.Facilities.AnyAsync(f => f.WorkspaceId == workspaceId && f.Name == name));
        form.Name = name;

        var result = await _workspaces.SaveAsync(workspaceId, form);
        if (!result.IsValid) return Errors(result);

        _db.FacilityPositions.Add(new FacilityPosition { FacilityId = form.Id, X = x, Y = y });
        await _db.SaveChangesAsync();
        return Json(new { id = form.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Move(int workspaceId, int id, int x, int y)
    {
        if (!await CanEdit(workspaceId) ||
            !await _db.Facilities.AnyAsync(f => f.Id == id && f.WorkspaceId == workspaceId)) return NotFound();

        var place = await _db.FacilityPositions.FirstOrDefaultAsync(p => p.FacilityId == id);
        if (place == null) _db.FacilityPositions.Add(new FacilityPosition { FacilityId = id, X = x, Y = y });
        else (place.X, place.Y) = (x, y);
        await _db.SaveChangesAsync();
        return Json(new { });
    }

    [HttpPost]
    public async Task<IActionResult> Save(int workspaceId, [FromBody] FacilityForm form)
    {
        if (!await CanEdit(workspaceId) || form.Id == 0) return NotFound();
        var result = await _workspaces.SaveAsync(workspaceId, form);
        return result.IsValid ? Json(new { }) : Errors(result);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int workspaceId, int id)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        await _workspaces.DeleteFacilityAsync(workspaceId, id);
        return Json(new { });
    }

    // Dragging from one facility to another connects every service the first can give the second.
    [HttpPost]
    public async Task<IActionResult> Connect(int workspaceId, int from, int to)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        var supplies = await _db.FacilityServices.Where(a => a.FacilityId == from && a.Supply > 0).ToListAsync();
        var needs = await _db.FacilityServices.Where(a => a.FacilityId == to && a.Demand > 0).ToListAsync();

        var problems = new List<string>();
        var made = 0;
        foreach (var need in needs)
        {
            var supply = supplies.FirstOrDefault(s => s.ServiceId == need.ServiceId);
            if (supply == null) continue;

            var used = await _db.Dependencies
                .Where(d => d.SupplierId == from && d.ServiceId == need.ServiceId).ToListAsync();
            var amount = Math.Max(1, Math.Min(need.Demand, supply.Supply - used.Sum(d => d.Amount)));
            var result = await _connections.AddDependencyAsync(workspaceId,
                new Dependency { SupplierId = from, ConsumerId = to, ServiceId = need.ServiceId, Amount = amount });

            if (result.IsValid) made++;
            else problems.AddRange(result.AllMessages());
        }

        if (made > 0) return Json(new { });
        if (problems.Count == 0) problems.Add("The first facility supplies nothing that the second one needs.");
        return Json(new { errors = problems });
    }

    [HttpPost]
    public async Task<IActionResult> Disconnect(int workspaceId, int id)
    {
        if (!await CanEdit(workspaceId)) return NotFound();
        await _connections.DeleteDependencyAsync(workspaceId, id);
        return Json(new { });
    }

    // Running a test changes nothing, so viewers may do it too.
    [HttpPost]
    public async Task<IActionResult> Run(int workspaceId, int id)
    {
        if (await Role(workspaceId) == null) return NotFound();
        var page = await _simulation.RunAsync(workspaceId, new[] { id });
        return Json(new { ids = page.Options.Select(o => o.Id), frames = page.Frames });
    }

    private IActionResult Errors(FormValidationResult result) => Json(new { errors = result.AllMessages() });
}
