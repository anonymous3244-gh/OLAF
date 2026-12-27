using OLAF.Domain.Facilities;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Application.Facilities;

public interface IFacilityService
{
	Task<Facility[]> GetAllAsync(CancellationToken ct = default);
	Task<Facility[]> GetActiveAsync(CancellationToken ct = default);
	Task<Facility?> GetByIdAsync(string id, CancellationToken ct = default);
	Task<Facility?> GetByIdIncludingInactiveAsync(string id, CancellationToken ct = default);
	Task<Facility> CreateAsync(string name, string[] tags, System.TimeSpan cleaningDuration, FacilityChecklistItem[] checklist, CancellationToken ct = default);
	Task<bool> UpdateAsync(string id, string name, string[] tags, System.TimeSpan cleaningDuration, CancellationToken ct = default);
	Task<bool> UpdateChecklistAsync(string id, FacilityChecklistItem[] checklist, CancellationToken ct = default);
	Task<bool> SetActiveAsync(string id, bool isActive, CancellationToken ct = default);
}
