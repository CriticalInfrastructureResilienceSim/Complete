using Cirs.Web.Models;

namespace Cirs.Web.Validators;

// Rules for dependencies and physical links. Errors are form level, shown at the top of the page.
public class ConnectionValidator
{
    public FormValidationResult ValidateDependency(Dependency d, FacilityService? supplier, FacilityService? consumer)
    {
        var result = new FormValidationResult();
        if (d.SupplierId == d.ConsumerId) result.Add("", "A facility cannot supply itself.");
        if (supplier == null || supplier.Supply == 0) result.Add("", "The supplier does not supply that service.");
        if (consumer == null || consumer.Demand == 0) result.Add("", "The consumer does not need that service.");
        if (d.Amount <= 0) result.Add("", "Amount must be more than zero.");
        return result;
    }

    public FormValidationResult ValidateLink(PhysicalLink link)
    {
        var result = new FormValidationResult();
        if (link.SiteAId == link.SiteBId) result.Add("", "Choose two different sites.");
        if (link.Distance <= 0) result.Add("", "Distance must be more than zero.");
        if (link.RepairCost < 0) result.Add("", "Repair cost cannot be negative.");
        return result;
    }
}
