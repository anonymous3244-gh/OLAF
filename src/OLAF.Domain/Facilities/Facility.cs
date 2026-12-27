using System;
using System.Collections.Generic;
using System.Linq;

namespace OLAF.Domain.Facilities;

public sealed class Facility
{
	public Facility(string id, string name, IEnumerable<string> tags, TimeSpan cleaningDuration, bool isActive = true)
	{
		if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A facility identifier is required.", nameof(id));
		if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A facility name is required.", nameof(name));
		if (cleaningDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(cleaningDuration));
		Id = id;
		Name = name;
		Tags = tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		CleaningDuration = cleaningDuration;
		IsActive = isActive;
	}

	public string Id { get; }
	public string Name { get; }
	public string[] Tags { get; }
	public TimeSpan CleaningDuration { get; }
	public bool IsActive { get; }
}