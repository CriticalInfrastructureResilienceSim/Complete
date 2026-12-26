using Cirs.Web.Data;
using Cirs.Web.Models;
using Cirs.Web.Validators;
using Cirs.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cirs.Web.Services;

// Database work for workspaces and their facilities.
public class WorkspaceService
{
    private readonly AppDbContext _db;
    private readonly FacilityValidator _validator;

    public WorkspaceService(AppDbContext db, FacilityValidator validator)
    {
        _db = db;
        _validator = validator;
    }

    // The user's role in a workspace, or null if they have no access.
    public async Task<string?> RoleAsync(int workspaceId, int userId)
    {
        var workspace = await _db.Workspaces.FirstOrDefaultAsync(w => w.Id == workspaceId);
        if (workspace == null) return null;
        if (workspace.OwnerId == userId) return WorkspaceRoles.Owner;

        var member = await _db.WorkspaceMembers
            .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId);
        return member?.Role;
    }

    public Task<List<Workspace>> ListAsync(int userId) => _db.Workspaces
        .Where(w => w.OwnerId == userId || _db.WorkspaceMembers.Any(m => m.WorkspaceId == w.Id && m.UserId == userId))
        .OrderBy(w => w.Name)
        .ToListAsync();

    public async Task<int> CreateAsync(string name, int userId)
    {
        var workspace = new Workspace { Name = name.Trim(), OwnerId = userId };
        _db.Workspaces.Add(workspace);
        await _db.SaveChangesAsync();
        return workspace.Id;
    }

    public async Task DeleteAsync(int workspaceId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Facilities go first because the database will not drop a town or type that is still in use.
        _db.Facilities.RemoveRange(await _db.Facilities.Where(f => f.WorkspaceId == workspaceId).ToListAsync());
        await _db.SaveChangesAsync();

        var workspace = await _db.Workspaces.FirstOrDefaultAsync(w => w.Id == workspaceId);
        if (workspace != null) _db.Workspaces.Remove(workspace);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<WorkspacePage> PageAsync(int workspaceId, string role)
    {
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        var facilities = await _db.Facilities.Where(f => f.WorkspaceId == workspaceId).OrderBy(f => f.Name).ToListAsync();
        var types = await TypesAsync(workspaceId);
        var towns = await _db.Towns.Where(t => t.WorkspaceId == workspaceId).ToListAsync();

        var items = facilities.Select(f => new FacilityListItem(f.Id, f.Name,
            types.First(t => t.Id == f.FacilityTypeId).Name,
            towns.First(t => t.Id == f.TownId).Name,
            f.Criticality, f.IsOnline)).ToList();

        return new WorkspacePage(workspace, role != WorkspaceRoles.Viewer, items);
    }

    // Loads the form for a new facility (id 0) or an existing one. Null if the id is not in this workspace.
    public async Task<FacilityForm?> FormAsync(int workspaceId, int id)
    {
        var form = new FacilityForm();
        var amounts = new List<FacilityService>();

        if (id != 0)
        {
            var facility = await _db.Facilities.FirstOrDefaultAsync(f => f.Id == id && f.WorkspaceId == workspaceId);
            if (facility == null) return null;

            var town = await _db.Towns.FirstAsync(t => t.Id == facility.TownId);
            form = new FacilityForm
            {
                Id = facility.Id, Version = facility.Version, Name = facility.Name,
                FacilityTypeId = facility.FacilityTypeId, Town = town.Name, Capacity = facility.Capacity,
                Criticality = facility.Criticality, IsOnline = facility.IsOnline
            };
            amounts = await _db.FacilityServices.Where(s => s.FacilityId == id).ToListAsync();
        }

        var services = await _db.Services
            .Where(s => s.WorkspaceId == null || s.WorkspaceId == workspaceId).OrderBy(s => s.Id).ToListAsync();

        form.Services = services.Select(service =>
        {
            var saved = amounts.FirstOrDefault(a => a.ServiceId == service.Id);
            return new ServiceRow
            {
                ServiceId = service.Id, Label = $"{service.Name} ({service.Unit})",
                Supply = saved?.Supply ?? 0, Demand = saved?.Demand ?? 0, Backup = saved?.Backup ?? 0
            };
        }).ToList();
        return form;
    }

    public async Task<FacilityPage> FacilityPageAsync(int workspaceId, FacilityForm form) => new(
        workspaceId, form, await TypesAsync(workspaceId),
        await _db.Towns.Where(t => t.WorkspaceId == workspaceId).Select(t => t.Name).ToListAsync());

    public async Task<FormValidationResult> SaveAsync(int workspaceId, FacilityForm form)
    {
        var result = _validator.Validate(form);
        if (!result.IsValid) return result;

        var name = form.Name.Trim();
        if (await _db.Facilities.AnyAsync(f => f.WorkspaceId == workspaceId && f.Name == name && f.Id != form.Id))
        {
            result.Add(nameof(form.Name), FacilityValidator.DuplicateName);
            return result;
        }

        var types = await TypesAsync(workspaceId);
        if (types.All(t => t.Id != form.FacilityTypeId))
        {
            result.Add(nameof(form.FacilityTypeId), "Choose a facility type.");
            return result;
        }

        if (form.Id != 0 && await BreaksConnections(form))
        {
            result.Add(nameof(form.Services),
                "Existing connections use a service you removed, or more than the new supply. Change the connections first.");
            return result;
        }

        var facility = new Facility { WorkspaceId = workspaceId };
        if (form.Id != 0)
        {
            var existing = await _db.Facilities.FirstOrDefaultAsync(f => f.Id == form.Id && f.WorkspaceId == workspaceId);
            if (existing == null || existing.Version != form.Version)
            {
                result.Add(string.Empty, FacilityValidator.Changed);
                return result;
            }
            facility = existing;
            facility.Version++;
        }

        // The town, facility and amounts are saved together or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var townName = form.Town.Trim();
        var town = await _db.Towns.FirstOrDefaultAsync(t => t.WorkspaceId == workspaceId && t.Name == townName);
        if (town == null)
        {
            town = new Town { WorkspaceId = workspaceId, Name = townName };
            _db.Towns.Add(town);
            await _db.SaveChangesAsync();
        }

        facility.Name = name;
        facility.TownId = town.Id;
        facility.FacilityTypeId = form.FacilityTypeId;
        facility.Capacity = form.Capacity;
        facility.Criticality = form.Criticality;
        facility.IsOnline = form.IsOnline;
        if (form.Id == 0) _db.Facilities.Add(facility);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            result.Add(string.Empty, FacilityValidator.Changed);
            return result;
        }

        await SaveAmountsAsync(facility, form);
        await transaction.CommitAsync();
        form.Id = facility.Id;
        return result;
    }

    public async Task DeleteFacilityAsync(int workspaceId, int id)
    {
        var facility = await _db.Facilities.FirstOrDefaultAsync(f => f.Id == id && f.WorkspaceId == workspaceId);
        if (facility == null) return;
        _db.Facilities.Remove(facility);
        await _db.SaveChangesAsync();
    }

    private async Task<bool> BreaksConnections(FacilityForm form)
    {
        var used = await _db.Dependencies
            .Where(d => d.SupplierId == form.Id || d.ConsumerId == form.Id).ToListAsync();

        // Lowering a supply below what is already promised is not allowed either.
        var overloaded = form.Services.Any(row =>
            used.Where(d => d.SupplierId == form.Id && d.ServiceId == row.ServiceId).Sum(d => (long)d.Amount) > row.Supply);

        return overloaded || used.Any(d =>
        {
            var row = form.Services.FirstOrDefault(r => r.ServiceId == d.ServiceId);
            return d.SupplierId == form.Id ? row == null || row.Supply == 0 : row == null || row.Demand == 0;
        });
    }

    private Task<List<FacilityType>> TypesAsync(int workspaceId) => _db.FacilityTypes
        .Where(t => t.WorkspaceId == null || t.WorkspaceId == workspaceId).OrderBy(t => t.Name).ToListAsync();

    private async Task SaveAmountsAsync(Facility facility, FacilityForm form)
    {
        // Ignore any service id that does not belong to this workspace.
        var allowed = await _db.Services
            .Where(s => s.WorkspaceId == null || s.WorkspaceId == facility.WorkspaceId).Select(s => s.Id).ToListAsync();

        var rows = form.Services.Where(r => allowed.Contains(r.ServiceId) && (r.Supply > 0 || r.Demand > 0))
            .Select(r => new FacilityService
            {
                FacilityId = facility.Id, ServiceId = r.ServiceId,
                Supply = r.Supply, Demand = r.Demand, Backup = r.Backup
            }).ToList();

        // A new facility with every box left at zero takes the usual values for its type.
        if (form.Id == 0 && rows.Count == 0)
        {
            var defaults = await _db.FacilityTypeServices.Where(t => t.FacilityTypeId == facility.FacilityTypeId).ToListAsync();
            rows = defaults.Select(d => new FacilityService
            {
                FacilityId = facility.Id, ServiceId = d.ServiceId,
                Supply = d.Supply, Demand = d.Demand, Backup = d.Backup
            }).ToList();
        }

        _db.FacilityServices.RemoveRange(await _db.FacilityServices.Where(s => s.FacilityId == facility.Id).ToListAsync());
        await _db.SaveChangesAsync();
        _db.FacilityServices.AddRange(rows);
        await _db.SaveChangesAsync();
    }
}
