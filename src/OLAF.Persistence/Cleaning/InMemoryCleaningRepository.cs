using OLAF.Contracts.Persistence.Cleaning;
using OLAF.Domain.Cleaning;
using OLAF.Domain.Reservations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Persistence.Cleaning;

public sealed class InMemoryCleaningRepository : ICleaningRepository
{
	private readonly Dictionary<int, CleaningWorkflow> _items = new();
	private readonly object _sync = new();
	public Task<CleaningWorkflow> GetOrCreateAsync(Reservation reservation, IReadOnlyList<CleaningChecklistTemplateItem> checklist, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (!_items.TryGetValue(reservation.Id, out var workflow))
			{
				workflow = new CleaningWorkflow(reservation.Id, reservation.FacilityId, reservation.StartsAt, reservation.EndsAt, checklist);
				_items.Add(reservation.Id, workflow);
			}
			return Task.FromResult(workflow);
		}
	}
	public Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.GetValueOrDefault(reservationId));
	}
	public Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.Values.Where(x => x.IsAvailableToStaff || x.AssignedStaffId == staffId && (x.Status == CleaningStatus.Pending || x.Status == CleaningStatus.CorrectionRequested)).OrderBy(x => x.StartsAt).ToArray());
	}
	public Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.Values.Where(x => x.Status == CleaningStatus.ReadyForReview).OrderBy(x => x.EndsAt).ToArray());
	}
	public Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false);
			if (_items.Values.Any(x => x.AssignedStaffId == staffId && x.Status != CleaningStatus.Approved)) throw new InvalidOperationException("You already have an active cleaning task. Finish it before claiming another.");
			workflow.Claim(staffId); return Task.FromResult(true);
		}
	}
	public Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) { if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false); workflow.SaveProgress(staffId, updates); return Task.FromResult(true); }
	}
	public Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) { if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false); workflow.Submit(staffId); return Task.FromResult(true); }
	}
	public Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, DateTimeOffset reviewedAt, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) { if (!_items.TryGetValue(reservationId, out var workflow)) return Task.FromResult(false); workflow.Review(reviewerId, approved, comments, reviewedAt); return Task.FromResult(true); }
	}
}