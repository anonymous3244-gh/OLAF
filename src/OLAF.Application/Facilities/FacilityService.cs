using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Persistence.Facilities;
using OLAF.Domain.Facilities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Facilities;

public sealed class FacilityService(IFacilityRepository repository) : IFacilityService
{
	public Task<Facility[]> GetAllAsync(CancellationToken ct = default) => repository.GetAllAsync(ct);
	public Task<Facility[]> GetActiveAsync(CancellationToken ct = default) => repository.GetActiveAsync(ct);
	public Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default) => repository.GetByIdAsync(id, ct);
	public Task<Facility?> GetByIdIncludingInactiveAsync(string id, CancellationToken ct = default) => repository.GetByIdIncludingInactiveAsync(id, ct);

	public Task<Facility> CreateAsync(string name, string[] tags, TimeSpan cleaningDuration, FacilityChecklistItem[] checklist, CancellationToken ct = default)
	{
		Validate(name, cleaningDuration);
		return repository.CreateAsync(new NewFacility(name.Trim(), NormalizeTags(tags), cleaningDuration, NormalizeChecklist(checklist)), ct);
	}

	public async Task<bool> UpdateAsync(string id, string name, string[] tags, TimeSpan cleaningDuration, CancellationToken ct = default)
	{
		Validate(name, cleaningDuration);
		var current = await repository.GetByIdIncludingInactiveAsync(id, ct);
		return current is not null && await repository.UpdateAsync(current.Update(name, NormalizeTags(tags), cleaningDuration), ct);
	}

	public async Task<bool> UpdateChecklistAsync(string id, FacilityChecklistItem[] checklist, CancellationToken ct = default)
	{
		var current = await repository.GetByIdIncludingInactiveAsync(id, ct);
		if (current is null) return false;
		return await repository.UpdateAsync(current.WithChecklist(NormalizeChecklist(checklist)), ct);
	}

	public Task<bool> SetActiveAsync(string id, bool isActive, CancellationToken ct = default)
		=> repository.SetActiveAsync(id, isActive, ct);

	private static void Validate(string name, TimeSpan duration)
	{
		if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A unit name is required.", nameof(name));
		if (duration <= TimeSpan.Zero || duration > TimeSpan.FromDays(1)) throw new ArgumentOutOfRangeException(nameof(duration), "Cleaning duration must be greater than zero and no more than 24 hours.");
	}

	private static FacilityChecklistItem[] NormalizeChecklist(FacilityChecklistItem[] checklist)
	{
		var normalized = checklist.Select((x, i) => x with { SortOrder = i + 1 }).ToArray();
		if (normalized.Length == 0 || normalized.Any(x => string.IsNullOrWhiteSpace(x.Title) || string.IsNullOrWhiteSpace(x.ReferencePhoto) || !IsAllowedReferencePhoto(x.ReferencePhoto)))
			throw new ArgumentException("A unit must have at least one checklist item, and every item requires a title and a valid reference photo.");
		return normalized;
	}

	private static bool IsAllowedReferencePhoto(string photo)
	{
		const string uploadPrefix = "/uploads/cleaning/";
		if (photo.StartsWith(uploadPrefix, StringComparison.Ordinal))
		{
			var parts = photo[uploadPrefix.Length..].Split('.');
			return parts.Length == 2 && Guid.TryParseExact(parts[0], "N", out _)
				&& parts[1] is "jpg" or "png" or "webp";
		}

		var seedPaths = new[]
		{
			"/_content/OLAF.Web/images/cleaning/entry.svg",
			"/_content/OLAF.Web/images/cleaning/kitchen.svg",
			"/_content/OLAF.Web/images/cleaning/bathroom.svg",
			"/_content/OLAF.Web/images/cleaning/bedroom.svg",
			"/_content/OLAF.Web/images/cleaning/living.svg"
		};
		return seedPaths.Contains(photo, StringComparer.Ordinal);
	}

	private static string[] NormalizeTags(string[] tags)
		=> tags.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
}
