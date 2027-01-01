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
		var normalizedTags = tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		Name = name.Trim();
		Tags = normalizedTags;
		CleaningDuration = cleaningDuration;
		IsActive = isActive;
		Checklist = (checklist ?? Array.Empty<FacilityChecklistItem>()).OrderBy(x => x.SortOrder).ToArray();
	}

	public string Id { get; }
	public string Name { get; private set; }
	public string[] Tags { get; private set; }
	public TimeSpan CleaningDuration { get; private set; }
	public bool IsActive { get; private set; }
	public FacilityChecklistItem[] Checklist { get; private set; }

	public Facility Update(string name, IEnumerable<string> tags, TimeSpan cleaningDuration)
	{
		if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A facility name is required.", nameof(name));
		if (cleaningDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(cleaningDuration));
		Name = name.Trim();
		Tags = tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		CleaningDuration = cleaningDuration;
		return this;
	}

	public Facility WithChecklist(IEnumerable<FacilityChecklistItem> checklist)
	{
		var orderedChecklist = checklist.OrderBy(x => x.SortOrder).ToArray();
		Checklist = orderedChecklist;
		return this;
	}

	public Facility SetActive(bool isActive)
	{
		IsActive = isActive;
		return this;
	}
}
