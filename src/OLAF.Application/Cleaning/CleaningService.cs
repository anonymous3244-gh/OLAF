using OLAF.Contracts.Application.Cleaning;
using OLAF.Contracts.Application.Reservations;
using OLAF.Contracts.Persistence.Cleaning;
using OLAF.Domain.Cleaning;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Cleaning;

public sealed class CleaningService(ICleaningRepository cleaning, IReservationService reservations, System.TimeProvider timeProvider) : ICleaningService
{
	public async Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default)
	{
		await EnsureWorkflowsAsync(ct);
		return await cleaning.GetStaffTasksAsync(staffId, ct);
	}

	public Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default)
		=> cleaning.GetOrCreateAsync(reservationId, ct);

	public async Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default)
	{
		await EnsureWorkflowsAsync(ct);
		return await cleaning.GetReviewQueueAsync(ct);
	}

	public async Task PrepareFacilityChecklistChangeAsync(string facilityId, CancellationToken ct = default)
	{
		var reservationsToClean = await reservations.GetCleaningReservationsAsync(ct);
		var reservationIds = reservationsToClean
			.Where(x => x.FacilityId == facilityId)
			.Select(x => x.Id)
			.ToArray();

		await cleaning.GetOrCreateManyAsync(reservationIds, ct);
	}

	public Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default) => cleaning.ClaimAsync(reservationId, staffId, ct);
	public Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default) => cleaning.SaveProgressAsync(reservationId, staffId, updates, ct);
	public Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default) => cleaning.SubmitAsync(reservationId, staffId, ct);
	public Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, CancellationToken ct = default) => cleaning.ReviewAsync(reservationId, reviewerId, approved, comments, timeProvider.GetUtcNow(), ct);

	private async Task EnsureWorkflowsAsync(CancellationToken ct)
	{
		var reservationsToClean = await reservations.GetCleaningReservationsAsync(ct);
		await cleaning.GetOrCreateManyAsync(reservationsToClean.Select(x => x.Id).ToArray(), ct);
	}
}
