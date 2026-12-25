using Cirs.Web.Models;

namespace Cirs.Web.ViewModels;

public class FacilityForm
{
    public int Id { get; set; }
    public int Version { get; set; }
    public string Name { get; set; } = string.Empty;
    public int FacilityTypeId { get; set; }
    public string Town { get; set; } = string.Empty;
    public int Capacity { get; set; } = 100;
    public int Criticality { get; set; } = 50;
    public bool IsOnline { get; set; } = true;
    public List<ServiceRow> Services { get; set; } = new();
}

public class ServiceRow
{
    public int ServiceId { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Supply { get; set; }
    public int Demand { get; set; }
    public int Backup { get; set; }
}

public record FacilityListItem(int Id, string Name, string Type, string Town, int Criticality, bool IsOnline);
public record WorkspacePage(Workspace Workspace, bool CanEdit, List<FacilityListItem> Facilities);
public record FacilityPage(int WorkspaceId, FacilityForm Form, List<FacilityType> Types, List<string> Towns);
