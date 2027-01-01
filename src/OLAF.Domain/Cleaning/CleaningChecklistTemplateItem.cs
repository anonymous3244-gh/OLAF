namespace OLAF.Domain.Cleaning;

public sealed record CleaningChecklistTemplateItem(
	string Id,
	string Title,
	string ReferencePhoto,
	int SortOrder);