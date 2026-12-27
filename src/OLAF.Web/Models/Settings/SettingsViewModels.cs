using System.Collections.Generic;

namespace OLAF.Web.Models.Settings;

public sealed class UnitsViewModel
{
	public required OLAF.Domain.Facilities.Facility[] Units { get; init; }
	public bool IncludeInactive { get; init; }
}

public sealed class UnitEditViewModel
{
	public string? Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string? TagsText { get; set; }
	public double CleaningDurationHours { get; set; } = 1;
	public bool IsActive { get; set; } = true;
	public List<UnitChecklistItemInput> Checklist { get; set; } = new();
}

public sealed class UnitChecklistItemInput
{
	public string Id { get; set; } = string.Empty;
	public string Title { get; set; } = string.Empty;
	public string? ReferencePhoto { get; set; }
}
