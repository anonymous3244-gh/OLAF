using OLAF.Contracts.Persistence.Facilities;
using OLAF.Domain.Facilities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Persistence.Facilities;

public sealed class InMemoryFacilityRepository : IFacilityRepository
{
	private static readonly Facility[] Facilities =
	{
		new("unit01", "Unit 01", new[] { "Waterfront", "Large" }, TimeSpan.FromHours(1.5)),
		new("unit02", "Unit 02", new[] { "Waterfront", "Family" }, TimeSpan.FromHours(2)),
		new("unit03", "Unit 03", new[] { "Garden", "Large" }, TimeSpan.FromHours(1.5)),
		new("unit04", "Unit 04", new[] { "Garden", "Family" }, TimeSpan.FromHours(2))
	};

	public Task<Facility[]> GetActiveAsync(CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		return Task.FromResult(Facilities.Where(x => x.IsActive).ToArray());
	}

	public Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		return Task.FromResult(Facilities.FirstOrDefault(x => x.Id == id && x.IsActive));
	}
}