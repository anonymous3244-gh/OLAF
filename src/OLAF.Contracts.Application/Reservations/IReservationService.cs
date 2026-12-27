using OLAF.Domain.Reservations;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Application.Reservations;

public interface IReservationService
{
	Task<Reservation[]> GetCalendarAsync(DateTimeOffset from, DateTimeOffset to, string facilityId, bool includeCancelled = false, CancellationToken ct = default);
	Task<Reservation[]> GetCleaningReservationsAsync(CancellationToken ct = default);
	Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default);
	Task<Reservation?> CheckAvailabilityAsync(string facilityId, DateTimeOffset startsAt, DateTimeOffset endsAt, int? excludingId = null, CancellationToken ct = default);
	Task<Reservation[]> CreateAsync(string updatedBy, string facilityId, ReservationType type, DateTimeOffset startsAt, DateTimeOffset endsAt, int? customerId = null, CancellationToken ct = default);
	Task<Reservation?> UpdateAsync(string updatedBy, int id, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken ct = default);
	Task<bool> CancelAsync(string updatedBy, int id, CancellationToken ct = default);
}