using Cirs.Web.ViewModels;

namespace Cirs.Web.Validators;

public class FacilityValidator
{
    public const string DuplicateName = "Another facility in this workspace already has this name.";
    public const string Changed = "This facility changed since you opened it. Refresh the page and try again.";

    public FormValidationResult ValidateWorkspaceName(string? name)
    {
        var result = new FormValidationResult();
        CheckText(result, "name", "Workspace name", name, 100);
        return result;
    }

    public FormValidationResult Validate(FacilityForm form)
    {
        var result = new FormValidationResult();
        CheckText(result, nameof(form.Name), "Name", form.Name, 100);
        CheckText(result, nameof(form.Town), "Town", form.Town, 60);

        if (form.FacilityTypeId <= 0) result.Add(nameof(form.FacilityTypeId), "Choose a facility type.");
        if (form.Capacity < 0) result.Add(nameof(form.Capacity), "Capacity cannot be negative.");
        if (form.Criticality is < 0 or > 100) result.Add(nameof(form.Criticality), "Criticality must be from 0 to 100.");

        foreach (var row in form.Services)
        {
            if (row.Supply < 0 || row.Demand < 0 || row.Backup < 0)
                result.Add(nameof(form.Services), $"{row.Label}: amounts cannot be negative.");
            if (row.Backup > 0 && row.Demand == 0)
                result.Add(nameof(form.Services), $"{row.Label}: backup only makes sense when the facility needs this service.");
        }
        return result;
    }

    private static void CheckText(FormValidationResult result, string field, string label, string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) result.Add(field, $"{label} is required.");
        else if (value.Trim().Length > max) result.Add(field, $"{label} can be at most {max} characters.");
    }
}
