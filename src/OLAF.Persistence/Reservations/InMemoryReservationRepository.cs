using OLAF.Contracts.Persistence.Reservations;
using OLAF.Domain.Reservations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Persistence.Reservations;

public sealed class InMemoryReservationRepository : IReservationRepository
{
	private readonly List<Reservation> _items = new();
	private readonly object _sync = new();
	private int _nextId;

	public InMemoryReservationRepository()
	{
		var monday = DateTime.Today;
		monday = monday.AddDays(-((int)monday.DayOfWeek + 6) % 7);
		Seed("unit01", ReservationType.Customer, monday.AddHours(8), monday.AddHours(11), 1, "Alex Morgan");
		Seed("unit01", ReservationType.Cleaning, monday.AddHours(11.5), monday.AddHours(13), null, null);
		Seed("unit03", ReservationType.Offline, monday.AddHours(16), monday.AddHours(18.5), null, null);
		Seed("unit02", ReservationType.Customer, monday.AddDays(1).AddHours(11), monday.AddDays(1).AddHours(15), 2, "Jamie Wilson");
		Seed("unit04", ReservationType.Customer, monday.AddDays(1).AddHours(13), monday.AddDays(1).AddHours(16), 3, "Taylor Reed");
		Seed("unit04", ReservationType.Cleaning, monday.AddDays(1).AddHours(16.5), monday.AddDays(1).AddHours(18), null, null);
		Seed("unit02", ReservationType.Offline, monday.AddDays(2).AddHours(9), monday.AddDays(2).AddHours(12.5), null, null);
		Seed("unit01", ReservationType.Customer, monday.AddDays(2).AddHours(14), monday.AddDays(2).AddHours(17), 4, "Jordan Lee");
		Seed("unit03", ReservationType.Customer, monday.AddDays(3).AddHours(7.5), monday.AddDays(3).AddHours(10.5), 5, "Sam Parker");
		Seed("unit03", ReservationType.Cleaning, monday.AddDays(3).AddHours(11), monday.AddDays(3).AddHours(12.75), null, null);
		Seed("unit02", ReservationType.Customer, monday.AddDays(3).AddHours(15.5), monday.AddDays(3).AddHours(19), 6, "Casey Smith");
		Seed("unit04", ReservationType.Customer, monday.AddDays(4).AddHours(10), monday.AddDays(4).AddHours(13.25), 1, "Alex Morgan");
		Seed("unit04", ReservationType.Cleaning, monday.AddDays(4).AddHours(13.5), monday.AddDays(4).AddHours(15), null, null);
		Seed("unit01", ReservationType.Customer, monday.AddDays(5).AddHours(8), monday.AddDays(5).AddHours(11.5), 2, "Jamie Wilson");
	}

	private void Seed(string facilityId, ReservationType type, DateTime startsAt, DateTime endsAt, int? customerId, string? caption)
	{
		var start = new DateTimeOffset(DateTime.SpecifyKind(startsAt, DateTimeKind.Local)).ToUniversalTime();
		var end = new DateTimeOffset(DateTime.SpecifyKind(endsAt, DateTimeKind.Local)).ToUniversalTime();
		_items.Add(new Reservation(++_nextId, facilityId, type, start, end, customerId, caption, null, false, "seed", DateTimeOffset.UtcNow));
	}

	public Task<Reservation[]> GetCalendarAsync(DateTimeOffset from, DateTimeOffset to, string facilityId, bool includeCancelled, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.Where(x => x.FacilityId == facilityId && x.StartsAt < to && x.EndsAt > from && (includeCancelled || !x.IsCancelled)).OrderBy(x => x.StartsAt).ToArray());
	}

	public Task<Reservation[]> GetCleaningReservationsAsync(CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.Where(x => x.Type == ReservationType.Cleaning && !x.IsCancelled).OrderBy(x => x.StartsAt).ToArray());
	}

	public Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
	}

	public Task<Reservation?> FindConflictAsync(string facilityId, DateTimeOffset startsAt, DateTimeOffset endsAt, int? excludingId = null, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync) return Task.FromResult(_items.FirstOrDefault(x => x.FacilityId == facilityId && !x.IsCancelled && x.Id != excludingId && x.StartsAt < endsAt && startsAt < x.EndsAt));
	}

	public Task<Reservation[]> CreateAsync(NewReservation input, TimeSpan? cleaningDuration, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			if (_items.Any(x => x.FacilityId == input.FacilityId && !x.IsCancelled && x.StartsAt < input.EndsAt && input.StartsAt < x.EndsAt))
				throw new ReservationConflictException(_items.First(x => x.FacilityId == input.FacilityId && !x.IsCancelled && x.StartsAt < input.EndsAt && input.StartsAt < x.EndsAt));
			var cleaningStart = input.EndsAt;
			var cleaningEnd = cleaningDuration.HasValue ? cleaningStart + cleaningDuration.Value : cleaningStart;
			if (cleaningDuration.HasValue && _items.Any(x => x.FacilityId == input.FacilityId && !x.IsCancelled && x.StartsAt < cleaningEnd && cleaningStart < x.EndsAt))
				throw new ReservationConflictException(_items.First(x => x.FacilityId == input.FacilityId && !x.IsCancelled && x.StartsAt < cleaningEnd && cleaningStart < x.EndsAt));
			var reservationId = ++_nextId;
			var cleaningId = cleaningDuration.HasValue ? _nextId + 1 : (int?)null;
			var reservation = new Reservation(reservationId, input.FacilityId, input.Type, input.StartsAt, input.EndsAt, input.CustomerId, input.CustomerCaption, cleaningId, false, input.UpdatedBy, input.UpdatedAt);
			_items.Add(reservation);
			var created = new List<Reservation> { reservation };
			if (cleaningDuration.HasValue)
			{
				var cleaning = new Reservation(++_nextId, input.FacilityId, ReservationType.Cleaning, cleaningStart, cleaningEnd, null, null, null, false, input.UpdatedBy, input.UpdatedAt);
				_items.Add(cleaning);
				created.Add(cleaning);
			}
			return Task.FromResult(created.ToArray());
		}
	}

	public Task<Reservation?> UpdateAsync(int id, UpdatedReservation input, TimeSpan? cleaningDuration, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			var current = _items.FirstOrDefault(x => x.Id == id && !x.IsCancelled);
			if (current is null) return Task.FromResult<Reservation?>(null);
			var cleaning = current.AssociatedCleaningId is int cleaningId ? _items.FirstOrDefault(x => x.Id == cleaningId && !x.IsCancelled) : null;
			var updatedCleaningStart = input.EndsAt;
			var updatedCleaningEnd = cleaningDuration.HasValue ? updatedCleaningStart + cleaningDuration.Value : updatedCleaningStart;
			var conflict = _items.FirstOrDefault(x => x.FacilityId == current.FacilityId && !x.IsCancelled && x.Id != id && x.Id != cleaning?.Id && x.StartsAt < input.EndsAt && input.StartsAt < x.EndsAt);
			if (conflict is not null) throw new ReservationConflictException(conflict);
			if (cleaning is not null)
			{
				conflict = _items.FirstOrDefault(x => x.FacilityId == current.FacilityId && !x.IsCancelled && x.Id != id && x.Id != cleaning.Id && x.StartsAt < updatedCleaningEnd && updatedCleaningStart < x.EndsAt);
				if (conflict is not null) throw new ReservationConflictException(conflict);
			}
			var updated = current.Update(input.StartsAt, input.EndsAt, input.UpdatedBy, input.UpdatedAt);
			_items[_items.IndexOf(current)] = updated;
			if (cleaning is not null) _items[_items.IndexOf(cleaning)] = cleaning.Update(updatedCleaningStart, updatedCleaningEnd, input.UpdatedBy, input.UpdatedAt);
			return Task.FromResult<Reservation?>(updated);
		}
	}

	public Task<bool> CancelAsync(int id, string updatedBy, DateTimeOffset updatedAt, CancellationToken ct = default)
	{
		ct.ThrowIfCancellationRequested();
		lock (_sync)
		{
			var current = _items.FirstOrDefault(x => x.Id == id && !x.IsCancelled);
			if (current is null) return Task.FromResult(false);
			_items[_items.IndexOf(current)] = current.Cancel(updatedBy, updatedAt);
			if (current.AssociatedCleaningId is int cleaningId)
			{
				var cleaning = _items.FirstOrDefault(x => x.Id == cleaningId && !x.IsCancelled);
				if (cleaning is not null) _items[_items.IndexOf(cleaning)] = cleaning.Cancel(updatedBy, updatedAt);
			}
			return Task.FromResult(true);
		}
	}
}

