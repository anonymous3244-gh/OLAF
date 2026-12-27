using OLAF.Domain.Cleaning;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Application.Cleaning;

public interface ICleaningService
{
	Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default);
	Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default);
	Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default);
	Task PrepareFacilityChecklistChangeAsync(string facilityId, CancellationToken ct = default);
	Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default);
	Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default);
	Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default);
	Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, CancellationToken ct = default);
}
