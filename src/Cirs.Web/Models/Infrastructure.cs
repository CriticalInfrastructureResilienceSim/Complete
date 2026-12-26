namespace Cirs.Web.Models;

public class Workspace
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsPublic { get; set; }
    public int? CopiedFromId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class WorkspaceMember
{
    public int WorkspaceId { get; set; }
    public int UserId { get; set; }
    public string Role { get; set; } = WorkspaceRoles.Viewer;
}

public static class WorkspaceRoles
{
    public const string Owner = "Owner";
    public const string Editor = "Editor";
    public const string Viewer = "Viewer";
}

public class Town
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Service
{
    public int Id { get; set; }
    public int? WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
}

public class FacilityType
{
    public int Id { get; set; }
    public int? WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class FacilityTypeService
{
    public int FacilityTypeId { get; set; }
    public int ServiceId { get; set; }
    public int Supply { get; set; }
    public int Demand { get; set; }
    public int Backup { get; set; }
}

public class Facility
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public int TownId { get; set; }
    public int FacilityTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int Criticality { get; set; }
    public bool IsOnline { get; set; } = true;

    // Goes up on every save, so two editors cannot silently overwrite each other.
    public int Version { get; set; } = 1;
}

// Where a facility sits on the map.
public class FacilityPosition
{
    public int FacilityId { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
}

public class FacilityService
{
    public int FacilityId { get; set; }
    public int ServiceId { get; set; }
    public int Supply { get; set; }
    public int Demand { get; set; }
    public int Backup { get; set; }
}

// A supplier gives some amount of one service to a consumer.
public class Dependency
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public int ConsumerId { get; set; }
    public int ServiceId { get; set; }
    public int Amount { get; set; }
    public bool IsActive { get; set; } = true;
}

// A road or cable between two sites. It works in both directions.
public class PhysicalLink
{
    public int Id { get; set; }
    public int SiteAId { get; set; }
    public int SiteBId { get; set; }
    public int Distance { get; set; }
    public int RepairCost { get; set; }
    public bool IsOpen { get; set; } = true;
}
