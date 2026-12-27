using OLAF.Domain.Facilities;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Application.Facilities;

public interface IFacilityService
{
	Task<Facility[]> GetActiveAsync(CancellationToken ct = default);
	Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default);
}