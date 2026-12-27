using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Persistence.Facilities;
using OLAF.Domain.Facilities;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Facilities;

public sealed class FacilityService(IFacilityRepository repository) : IFacilityService
{
	public Task<Facility[]> GetActiveAsync(CancellationToken ct = default) => repository.GetActiveAsync(ct);
	public Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default) => repository.GetByIdAsync(id, ct);
}