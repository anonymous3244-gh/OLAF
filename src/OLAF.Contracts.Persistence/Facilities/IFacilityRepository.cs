using OLAF.Domain.Facilities;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Persistence.Facilities;

public interface IFacilityRepository
{
	Task<Facility[]> GetActiveAsync(CancellationToken ct = default);
	Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default);
}