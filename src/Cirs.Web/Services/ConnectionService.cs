using Cirs.Web.Data;
using Cirs.Web.Models;
using Cirs.Web.Validators;
using Cirs.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cirs.Web.Services;

// Database work for the two networks inside a workspace.
public class ConnectionService
{
    private readonly AppDbContext _db;
    private readonly ConnectionValidator _validator;

    public ConnectionService(AppDbContext db, ConnectionValidator validator)
    {
        _db = db;
        _validator = validator;
    }

    public async Task<ConnectionPage> PageAsync(int workspaceId, bool canEdit)
    {
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        var facilities = await _db.Facilities.Where(f => f.WorkspaceId == workspaceId).OrderBy(f => f.Name).ToListAsync();
        var ids = facilities.Select(f => f.Id).ToList();
        var services = await _db.Services
            .Where(s => s.WorkspaceId == null || s.WorkspaceId == workspaceId).OrderBy(s => s.Id).ToListAsync();
        var amounts = await _db.FacilityServices.Where(a => ids.Contains(a.FacilityId)).ToListAsync();
        var dependencies = await _db.Dependencies.Where(d => ids.Contains(d.SupplierId)).ToListAsync();
        var links = await _db.PhysicalLinks.Where(l => ids.Contains(l.SiteAId)).ToListAsync();

        string Name(int id) => facilities.First(f => f.Id == id).Name;
        string ServiceName(int id) => services.First(s => s.Id == id).Name;
        string List(IEnumerable<FacilityService> rows) => string.Join(", ", rows.Select(r => ServiceName(r.ServiceId)));

        var sites = facilities.Select(f => new SiteOption(f.Id,
            $"{f.Name} (supplies: {List(amounts.Where(a => a.FacilityId == f.Id && a.Supply > 0))}; " +
            $"needs: {List(amounts.Where(a => a.FacilityId == f.Id && a.Demand > 0))})")).ToList();

        return new ConnectionPage(workspace, canEdit, sites, services,
            dependencies.Select(d => new DependencyRow(d.Id, Name(d.SupplierId), Name(d.ConsumerId),
                ServiceName(d.ServiceId), d.Amount, d.IsActive)).ToList(),
            links.Select(l => new LinkRow(l.Id, Name(l.SiteAId), Name(l.SiteBId), l.Distance, l.RepairCost, l.IsOpen)).ToList());
    }

    public async Task<FormValidationResult> AddDependencyAsync(int workspaceId, Dependency input)
    {
        if (!await BothInWorkspace(workspaceId, input.SupplierId, input.ConsumerId)) return Missing();

        var supplier = await _db.FacilityServices
            .FirstOrDefaultAsync(a => a.FacilityId == input.SupplierId && a.ServiceId == input.ServiceId);
        var consumer = await _db.FacilityServices
            .FirstOrDefaultAsync(a => a.FacilityId == input.ConsumerId && a.ServiceId == input.ServiceId);

        var result = _validator.ValidateDependency(input, supplier, consumer);
        if (!result.IsValid) return result;

        if (await _db.Dependencies.AnyAsync(d => d.SupplierId == input.SupplierId
                && d.ConsumerId == input.ConsumerId && d.ServiceId == input.ServiceId))
        {
            result.Add("", "That connection already exists. Edit it in the table instead.");
            return result;
        }

        input.Id = 0;
        if (!await CheckSupply(result, supplier!, input.Amount, 0)) return result;

        _db.Dependencies.Add(input);
        await _db.SaveChangesAsync();
        return result;
    }

    public async Task<FormValidationResult> AddLinkAsync(int workspaceId, PhysicalLink input)
    {
        if (!await BothInWorkspace(workspaceId, input.SiteAId, input.SiteBId)) return Missing();

        var result = _validator.ValidateLink(input);
        if (!result.IsValid) return result;

        // Always store the smaller id first, so A-B and B-A count as the same link.
        (input.SiteAId, input.SiteBId) = (Math.Min(input.SiteAId, input.SiteBId), Math.Max(input.SiteAId, input.SiteBId));

        if (await _db.PhysicalLinks.AnyAsync(l => l.SiteAId == input.SiteAId && l.SiteBId == input.SiteBId))
        {
            result.Add("", "Those two sites are already linked. Edit the link in the table instead.");
            return result;
        }

        input.Id = 0;
        _db.PhysicalLinks.Add(input);
        await _db.SaveChangesAsync();
        return result;
    }

    public async Task<FormValidationResult> UpdateDependencyAsync(int workspaceId, int id, int amount, bool isActive)
    {
        var found = await FindDependency(workspaceId, id);
        if (found == null) return Missing();

        var result = new FormValidationResult();
        if (amount <= 0)
        {
            result.Add("", "Amount must be more than zero.");
            return result;
        }

        var supplier = await _db.FacilityServices
            .FirstOrDefaultAsync(a => a.FacilityId == found.SupplierId && a.ServiceId == found.ServiceId);
        if (supplier == null || !await CheckSupply(result, supplier, amount, found.Id)) return result;

        found.Amount = amount;
        found.IsActive = isActive;
        await _db.SaveChangesAsync();
        return result;
    }

    public async Task<FormValidationResult> UpdateLinkAsync(int workspaceId, int id, int distance, int repairCost, bool isOpen)
    {
        var found = await FindLink(workspaceId, id);
        if (found == null) return Missing();

        var result = _validator.ValidateLink(new PhysicalLink
            { SiteAId = found.SiteAId, SiteBId = found.SiteBId, Distance = distance, RepairCost = repairCost });
        if (!result.IsValid) return result;

        found.Distance = distance;
        found.RepairCost = repairCost;
        found.IsOpen = isOpen;
        await _db.SaveChangesAsync();
        return result;
    }

    public async Task DeleteDependencyAsync(int workspaceId, int id)
    {
        var found = await FindDependency(workspaceId, id);
        if (found == null) return;
        _db.Dependencies.Remove(found);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteLinkAsync(int workspaceId, int id)
    {
        var found = await FindLink(workspaceId, id);
        if (found == null) return;
        _db.PhysicalLinks.Remove(found);
        await _db.SaveChangesAsync();
    }

    // A supplier cannot promise more than it produces. Inactive connections still count,
    // so switching one back on can never overload the supplier.
    private async Task<bool> CheckSupply(FormValidationResult result, FacilityService supplier, int amount, int ignoreId)
    {
        var others = await _db.Dependencies
            .Where(d => d.SupplierId == supplier.FacilityId && d.ServiceId == supplier.ServiceId && d.Id != ignoreId)
            .ToListAsync();
        long left = supplier.Supply - others.Sum(d => (long)d.Amount);
        if (amount <= left) return true;

        result.Add("", $"The supplier only has {Math.Max(0, left)} left of this service.");
        return false;
    }

    // These two make sure an id from another workspace cannot be edited.
    private async Task<Dependency?> FindDependency(int workspaceId, int id)
    {
        var found = await _db.Dependencies.FirstOrDefaultAsync(d => d.Id == id);
        return found != null && await BothInWorkspace(workspaceId, found.SupplierId, found.ConsumerId) ? found : null;
    }

    private async Task<PhysicalLink?> FindLink(int workspaceId, int id)
    {
        var found = await _db.PhysicalLinks.FirstOrDefaultAsync(l => l.Id == id);
        return found != null && await BothInWorkspace(workspaceId, found.SiteAId, found.SiteBId) ? found : null;
    }

    private async Task<bool> BothInWorkspace(int workspaceId, int a, int b) =>
        await _db.Facilities.AnyAsync(f => f.Id == a && f.WorkspaceId == workspaceId) &&
        await _db.Facilities.AnyAsync(f => f.Id == b && f.WorkspaceId == workspaceId);

    private static FormValidationResult Missing()
    {
        var result = new FormValidationResult();
        result.Add("", "That item is not in this workspace any more. Refresh the page.");
        return result;
    }
}
