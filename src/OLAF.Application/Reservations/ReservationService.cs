using OLAF.Contracts.Application.Customers;
using OLAF.Contracts.Application.Reservations;
using OLAF.Contracts.Persistence.Facilities;
using OLAF.Contracts.Persistence.Reservations;
using OLAF.Domain.Reservations;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Reservations;

public sealed class ReservationService(IReservationRepository reservations, IFacilityRepository facilities, ICustomerService customers, TimeProvider timeProvider) : IReservationService
{
	public Task<Reservation[]> GetCalendarAsync(DateTimeOffset from, DateTimeOffset to, string facilityId, bool includeCancelled = false, CancellationToken ct = default)
		=> reservations.GetCalendarAsync(from, to, facilityId, includeCancelled, ct);

	public Task<Reservation[]> GetCleaningReservationsAsync(CancellationToken ct = default)
		=> reservations.GetCleaningReservationsAsync(ct);

	public Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default) => reservations.GetByIdAsync(id, ct);

	public Task<Reservation?> CheckAvailabilityAsync(string facilityId, DateTimeOffset startsAt, DateTimeOffset endsAt, int? excludingId = null, CancellationToken ct = default)
	{
		ValidatePeriod(startsAt, endsAt);
		return reservations.FindConflictAsync(facilityId, startsAt, endsAt, excludingId, ct);
	}

	public async Task<Reservation[]> CreateAsync(string updatedBy, string facilityId, ReservationType type, DateTimeOffset startsAt, DateTimeOffset endsAt, int? customerId = null, CancellationToken ct = default)
	{
		ValidatePeriod(startsAt, endsAt);
		var facility = await facilities.GetByIdAsync(facilityId, ct) ?? throw new InvalidOperationException("The selected facility is unavailable.");
		string? caption = null;
		if (type == ReservationType.Customer)
		{
			if (!customerId.HasValue) throw new ArgumentException("Select a customer.", nameof(customerId));
			var customer = await customers.GetByIdAsync(customerId.Value, ct);
			if (customer is null || !customer.IsActive) throw new InvalidOperationException("The selected customer is unavailable.");
			caption = customer.DisplayCaption;
		}
		else if (customerId.HasValue) throw new ArgumentException("Only Customer reservations can reference a customer.", nameof(customerId));

		return await reservations.CreateAsync(new NewReservation(facilityId, type, startsAt, endsAt, customerId, caption, updatedBy, timeProvider.GetUtcNow()),
			type == ReservationType.Customer ? facility.CleaningDuration : null, ct);
	}

	public async Task<Reservation?> UpdateAsync(string updatedBy, int id, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken ct = default)
	{
		ValidatePeriod(startsAt, endsAt);
		var current = await reservations.GetByIdAsync(id, ct);
		if (current is null || current.IsCancelled) return null;
		if (current.Type == ReservationType.Customer && current.StartsAt <= timeProvider.GetUtcNow())
			throw new InvalidOperationException("A started Customer reservation cannot be changed because its associated cleaning period must remain unchanged.");
		var facility = await facilities.GetByIdIncludingInactiveAsync(current.FacilityId, ct);
		return await reservations.UpdateAsync(id, new UpdatedReservation(startsAt, endsAt, updatedBy, timeProvider.GetUtcNow()),
			current.Type == ReservationType.Customer ? facility?.CleaningDuration : null, ct);
	}

	public Task<bool> CancelAsync(string updatedBy, int id, CancellationToken ct = default)
		=> reservations.CancelAsync(id, updatedBy, timeProvider.GetUtcNow(), ct);

	private static void ValidatePeriod(DateTimeOffset startsAt, DateTimeOffset endsAt)
	{
		if (endsAt <= startsAt) throw new ArgumentException("The end must be later than the start.");
	}
}