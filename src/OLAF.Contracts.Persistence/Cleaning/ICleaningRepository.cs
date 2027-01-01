using OLAF.Domain.Cleaning;
using OLAF.Domain.Facilities;
using OLAF.Domain.Reservations;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Persistence.Cleaning;

public interface ICleaningRepository
{
	Task<CleaningWorkflow> GetOrCreateAsync(Reservation reservation, Facility facility, IReadOnlyList<CleaningChecklistTemplateItem> checklist, CancellationToken ct = default);
	Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default);
	Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default);
	Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default);
	Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default);
	Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default);
	Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default);
	Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, System.DateTimeOffset reviewedAt, CancellationToken ct = default);
}