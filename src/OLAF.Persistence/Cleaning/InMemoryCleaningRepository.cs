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

	public Task<CleaningWorkflow> GetOrCreateAsync(Reservation reservation, Facility facility, IReadOnlyList<CleaningChecklistTemplateItem> checklist, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		if (reservation.FacilityId != facility.Id) throw new ArgumentException("The reservation and facility do not match.", nameof(facility));

		lock (_sync)
		{
			if (!_items.TryGetValue(reservation.Id, out var workflow))
			{
				workflow = new CleaningWorkflow(reservation.Id, facility.Id, reservation.StartsAt, reservation.EndsAt, checklist);
				_items.Add(reservation.Id, workflow);
			}

			workflow.SetRelatedEntities(reservation, facility);
			return Task.FromResult(workflow);
		}
	}

	public async Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		CleaningWorkflow? workflow;
		lock (_sync) _items.TryGetValue(reservationId, out workflow);
		if (workflow is null) return null;

		var reservation = await reservations.GetByIdAsync(reservationId, ct);
		if (reservation is null || reservation.IsCancelled || reservation.Type != ReservationType.Cleaning) return null;
		var facility = await facilities.GetByIdIncludingInactiveAsync(reservation.FacilityId, ct);
		if (facility is null) return null;

		workflow.SetRelatedEntities(reservation, facility);
		return workflow;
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

			workflow.SetRelatedEntities(reservation, facility);
			result.Add(workflow);
		}

		return result.ToArray();
	}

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