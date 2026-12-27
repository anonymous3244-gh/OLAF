using OLAF.Domain.Facilities;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Persistence.Facilities;

public interface IFacilityRepository
{
	Task<Facility[]> GetAllAsync(CancellationToken ct = default);
	Task<Facility[]> GetActiveAsync(CancellationToken ct = default);
	Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default);
	Task<Facility?> GetByIdIncludingInactiveAsync(string id, CancellationToken ct = default);
	Task<Facility> CreateAsync(NewFacility input, CancellationToken ct = default);
	Task<bool> UpdateAsync(Facility facility, CancellationToken ct = default);
	Task<bool> SetActiveAsync(string id, bool isActive, CancellationToken ct = default);
}
