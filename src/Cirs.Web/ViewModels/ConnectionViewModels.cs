using Cirs.Web.Models;

namespace Cirs.Web.ViewModels;

public record SiteOption(int Id, string Label);
public record DependencyRow(int Id, string Supplier, string Consumer, string Service, int Amount, bool IsActive);
public record LinkRow(int Id, string SiteA, string SiteB, int Distance, int RepairCost, bool IsOpen);

public record ConnectionPage(
    Workspace Workspace, bool CanEdit, List<SiteOption> Sites, List<Service> Services,
    List<DependencyRow> Dependencies, List<LinkRow> Links);
