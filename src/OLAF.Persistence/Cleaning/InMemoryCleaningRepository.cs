using OLAF.Contracts.Persistence.Cleaning;
using OLAF.Contracts.Persistence.Facilities;
using OLAF.Contracts.Persistence.Reservations;
using OLAF.Domain.Cleaning;
using OLAF.Domain.Facilities;
using OLAF.Domain.Reservations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Persistence.Cleaning;

public sealed class InMemoryCleaningRepository(IReservationRepository reservations, IFacilityRepository facilities) : ICleaningRepository
{
	private readonly Dictionary<int, CleaningWorkflow> _items = new();
	private readonly object _sync = new();

	public async Task<CleaningWorkflow?> GetOrCreateAsync(int reservationId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();

		var reservation = await reservations.GetByIdAsync(reservationId, ct);
		if (reservation is null || reservation.Type != ReservationType.Cleaning || reservation.IsCancelled) return null;

		var facility = await facilities.GetByIdIncludingInactiveAsync(reservation.FacilityId, ct);
		if (facility is null) return null;

		lock (_sync)
		{
			if (_items.TryGetValue(reservationId, out var existing))
			{
				existing.AttachRelatedEntities(reservation, facility);
				return existing;
			}

			if (facility.Checklist.Length == 0) return null;

			var workflow = new CleaningWorkflow(
				reservation.Id,
				reservation.FacilityId,
				reservation.StartsAt,
				reservation.EndsAt,
				ToTemplate(facility));
			workflow.AttachRelatedEntities(reservation, facility);
			_items.Add(reservationId, workflow);
			return workflow;
		}
	}

	public async Task<CleaningWorkflow[]> GetOrCreateManyAsync(IReadOnlyList<int> reservationIds, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		if (reservationIds.Count == 0) return Array.Empty<CleaningWorkflow>();

		var requestedIds = reservationIds.ToHashSet();
		var currentReservations = await reservations.GetCleaningReservationsAsync(ct);
		var reservationById = currentReservations
			.Where(x => requestedIds.Contains(x.Id))
			.ToDictionary(x => x.Id);
		var currentFacilities = await facilities.GetAllAsync(ct);
		var facilityById = currentFacilities.ToDictionary(x => x.Id);
		var result = new List<CleaningWorkflow>(requestedIds.Count);

		lock (_sync)
		{
			foreach (var reservationId in reservationIds.Distinct())
			{
				if (!reservationById.TryGetValue(reservationId, out var reservation)) continue;
				if (!facilityById.TryGetValue(reservation.FacilityId, out var facility)) continue;

				if (_items.TryGetValue(reservationId, out var existing))
				{
					existing.AttachRelatedEntities(reservation, facility);
					result.Add(existing);
					continue;
				}

				if (facility.Checklist.Length == 0) continue;

				var workflow = new CleaningWorkflow(
					reservation.Id,
					reservation.FacilityId,
					reservation.StartsAt,
					reservation.EndsAt,
					ToTemplate(facility));
				workflow.AttachRelatedEntities(reservation, facility);
				_items.Add(reservationId, workflow);
				result.Add(workflow);
			}
		}

		return result.ToArray();
	}

	public async Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		CleaningWorkflow[] workflows;
		lock (_sync)
		{
			workflows = _items.Values
				.Where(x => x.IsAvailableToStaff || x.AssignedStaffId == staffId && (x.Status == CleaningStatus.Pending || x.Status == CleaningStatus.CorrectionRequested))
				.OrderBy(x => x.StartsAt)
				.ToArray();
		}

		return await AttachRelatedEntitiesAsync(workflows, ct);
	}

	public async Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		CleaningWorkflow[] workflows;
		lock (_sync)
		{
			workflows = _items.Values
				.Where(x => x.Status == CleaningStatus.ReadyForReview)
				.OrderBy(x => x.EndsAt)
				.ToArray();
		}

		return await AttachRelatedEntitiesAsync(workflows, ct);
	}

	private async Task<CleaningWorkflow[]> AttachRelatedEntitiesAsync(CleaningWorkflow[] workflows, CancellationToken ct)
	{
		if (workflows.Length == 0) return workflows;

		var currentReservations = await reservations.GetCleaningReservationsAsync(ct);
		var currentFacilities = await facilities.GetAllAsync(ct);
		var reservationById = currentReservations.ToDictionary(x => x.Id);
		var facilityById = currentFacilities.ToDictionary(x => x.Id);
		var result = new List<CleaningWorkflow>(workflows.Length);

		foreach (var workflow in workflows)
		{
			if (!reservationById.TryGetValue(workflow.ReservationId, out var reservation)) continue;
			if (!facilityById.TryGetValue(workflow.FacilityId, out var facility)) continue;

			workflow.AttachRelatedEntities(reservation, facility);
			result.Add(workflow);
		}

		return result.ToArray();
	}

	private static CleaningChecklistTemplateItem[] ToTemplate(Facility facility)
		=> facility.Checklist.Select(x => new CleaningChecklistTemplateItem(x.Id, x.Title, x.ReferencePhoto, x.SortOrder)).ToArray();

	public Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false);
			if (_items.Values.Any(x => x.AssignedStaffId == staffId && x.Status != CleaningStatus.Approved))
				throw new InvalidOperationException("You already have an active cleaning task. Finish it before claiming another.");
			workflow.Claim(staffId);
			return Task.FromResult(true);
		}
	}

	public Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false);
			workflow.SaveProgress(staffId, updates);
			return Task.FromResult(true);
		}
	}

	public Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false);
			workflow.Submit(staffId);
			return Task.FromResult(true);
		}
	}

	public Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, DateTimeOffset reviewedAt, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false);
			workflow.Review(reviewerId, approved, comments, reviewedAt);
			return Task.FromResult(true);
		}
	}
}
