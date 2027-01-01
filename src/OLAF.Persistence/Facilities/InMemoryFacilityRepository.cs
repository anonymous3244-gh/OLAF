using OLAF.Contracts.Persistence.Facilities;
using OLAF.Domain.Facilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Persistence.Facilities;

public sealed class InMemoryFacilityRepository : IFacilityRepository
{
	private readonly List<Facility> _facilities = new();
	private readonly object _sync = new();
	private int _nextId = 4;

	public InMemoryFacilityRepository()
	{
		_facilities.Add(new("unit01", "Unit 01", new[] { "Waterfront", "Large" }, TimeSpan.FromHours(1.5), checklist: SeedChecklist()));
		_facilities.Add(new("unit02", "Unit 02", new[] { "Waterfront", "Family" }, TimeSpan.FromHours(2), checklist: SeedChecklist()));
		_facilities.Add(new("unit03", "Unit 03", new[] { "Garden", "Large" }, TimeSpan.FromHours(1.5), checklist: SeedChecklist()));
		_facilities.Add(new("unit04", "Unit 04", new[] { "Garden", "Family" }, TimeSpan.FromHours(2), checklist: SeedChecklist()));
	}

	private static FacilityChecklistItem[] SeedChecklist()
	{
		var items = new[] { ("entry", "Entry and floors"), ("kitchen", "Kitchen and sink"), ("bathroom", "Bathroom and shower"), ("bedroom", "Bedroom and bed"), ("living", "Living area") };
		return items.Select((x, i) => new FacilityChecklistItem(x.Item1, x.Item2, "/_content/OLAF.Web/images/cleaning/" + x.Item1 + ".svg", i + 1)).ToArray();
	}

	public Task<Facility[]> GetAllAsync(CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_facilities.OrderBy(x => x.Name).ToArray());
	}

	public Task<Facility[]> GetActiveAsync(CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_facilities.Where(x => x.IsActive).OrderBy(x => x.Name).ToArray());
	}

	public Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_facilities.FirstOrDefault(x => x.Id == id && x.IsActive));
	}

	public Task<Facility?> GetByIdIncludingInactiveAsync(string id, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_facilities.FirstOrDefault(x => x.Id == id));
	}

	public Task<Facility> CreateAsync(NewFacility input, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			var facility = new Facility("unit" + (++_nextId).ToString("D2"), input.Name, input.Tags, input.CleaningDuration, checklist: input.Checklist);
			_facilities.Add(facility);
			return Task.FromResult(facility);
		}
	}

	public Task<bool> UpdateAsync(Facility facility, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			var index = _facilities.FindIndex(x => x.Id == facility.Id);
			if (index < 0) return Task.FromResult(false);
			var current = _facilities[index];
			if (!ReferenceEquals(current, facility))
			{
				current.Update(facility.Name, facility.Tags, facility.CleaningDuration);
				current.WithChecklist(facility.Checklist);
				current.SetActive(facility.IsActive);
			}
			return Task.FromResult(true);
		}
	}

	public Task<bool> SetActiveAsync(string id, bool isActive, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			var index = _facilities.FindIndex(x => x.Id == id);
			if (index < 0) return Task.FromResult(false);
			_facilities[index].SetActive(isActive);
			return Task.FromResult(true);
		}
	}
}
