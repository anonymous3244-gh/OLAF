using System;
using System.Collections.Generic;
using System.Linq;

namespace OLAF.Domain.Facilities;

public sealed record FacilityChecklistItem(string Id, string Title, string ReferencePhoto, int SortOrder);

public sealed record NewFacility(string Name, string[] Tags, TimeSpan CleaningDuration, FacilityChecklistItem[] Checklist);

public sealed class Facility
{
	public Facility(string id, string name, IEnumerable<string> tags, TimeSpan cleaningDuration, bool isActive = true, IEnumerable<FacilityChecklistItem>? checklist = null)
	{
		if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A facility identifier is required.", nameof(id));
		if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A facility name is required.", nameof(name));
		if (cleaningDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(cleaningDuration));
		Id = id;
		Name = name.Trim();
		Tags = tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		CleaningDuration = cleaningDuration;
		IsActive = isActive;
		Checklist = (checklist ?? Array.Empty<FacilityChecklistItem>()).OrderBy(x => x.SortOrder).ToArray();
	}

	public string Id { get; }
	public string Name { get; }
	public string[] Tags { get; }
	public TimeSpan CleaningDuration { get; }
	public bool IsActive { get; }
	public FacilityChecklistItem[] Checklist { get; }

	public Facility Update(string name, IEnumerable<string> tags, TimeSpan cleaningDuration)
		=> new(Id, name, tags, cleaningDuration, IsActive, Checklist);

	public Facility WithChecklist(IEnumerable<FacilityChecklistItem> checklist)
		=> new(Id, Name, Tags, CleaningDuration, IsActive, checklist);

	public Facility SetActive(bool isActive)
		=> new(Id, Name, Tags, CleaningDuration, isActive, Checklist);
}
