using OLAF.Contracts.Application.Cleaning;
using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Application.Reservations;
using OLAF.Contracts.Persistence.Cleaning;
using OLAF.Domain.Cleaning;
using OLAF.Domain.Facilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Cleaning;

public sealed class CleaningService(ICleaningRepository cleaning, IReservationService reservations, IFacilityService facilities, TimeProvider timeProvider) : ICleaningService
{
	public async Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default)
	{
		await EnsureWorkflowsAsync(ct);
		return await cleaning.GetStaffTasksAsync(staffId, ct);
	}

	public async Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default)
	{
		var reservation = await reservations.GetByIdAsync(reservationId, ct);
		if (reservation is null || reservation.Type != OLAF.Domain.Reservations.ReservationType.Cleaning || reservation.IsCancelled) return null;

		var facility = await facilities.GetByIdIncludingInactiveAsync(reservation.FacilityId, ct);
		if (facility is null || facility.Checklist.Length == 0) return null;

		return await cleaning.GetOrCreateAsync(reservation, facility, ToTemplate(facility), ct);
	}

	public async Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default)
	{
		await EnsureWorkflowsAsync(ct);
		return await cleaning.GetReviewQueueAsync(ct);
	}

	public async Task PrepareFacilityChecklistChangeAsync(string facilityId, CancellationToken ct = default)
	{
		var facility = await facilities.GetByIdIncludingInactiveAsync(facilityId, ct);
		if (facility is null) return;

		var checklist = ToTemplate(facility);
		var reservationsToClean = await reservations.GetCleaningReservationsAsync(ct);
		foreach (var reservation in reservationsToClean.Where(x => x.FacilityId == facilityId))
			await cleaning.GetOrCreateAsync(reservation, facility, checklist, ct);
	}

	public Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default) => cleaning.ClaimAsync(reservationId, staffId, ct);
	public Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default) => cleaning.SaveProgressAsync(reservationId, staffId, updates, ct);
	public Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default) => cleaning.SubmitAsync(reservationId, staffId, ct);
	public Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, CancellationToken ct = default) => cleaning.ReviewAsync(reservationId, reviewerId, approved, comments, timeProvider.GetUtcNow(), ct);

	private async Task EnsureWorkflowsAsync(CancellationToken ct)
	{
		var reservationsToClean = await reservations.GetCleaningReservationsAsync(ct);
		var allFacilities = await facilities.GetAllAsync(ct);
		var facilityById = allFacilities.ToDictionary(x => x.Id);

		foreach (var reservation in reservationsToClean)
		{
			if (facilityById.TryGetValue(reservation.FacilityId, out var facility) && facility.Checklist.Length > 0)
				await cleaning.GetOrCreateAsync(reservation, facility, ToTemplate(facility), ct);
		}
	}

	private static CleaningChecklistTemplateItem[] ToTemplate(Facility facility)
		=> facility.Checklist.Select(x => new CleaningChecklistTemplateItem(x.Id, x.Title, x.ReferencePhoto, x.SortOrder)).ToArray();
}