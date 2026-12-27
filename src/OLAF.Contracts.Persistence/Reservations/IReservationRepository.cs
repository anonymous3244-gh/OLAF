using OLAF.Domain.Reservations;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Persistence.Reservations;

public interface IReservationRepository
{
	Task<Reservation[]> GetCalendarAsync(DateTimeOffset from, DateTimeOffset to, string facilityId, bool includeCancelled, CancellationToken ct = default);
	Task<Reservation[]> GetCleaningReservationsAsync(CancellationToken ct = default);
	Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default);
	Task<Reservation?> FindConflictAsync(string facilityId, DateTimeOffset startsAt, DateTimeOffset endsAt, int? excludingId = null, CancellationToken ct = default);
	Task<Reservation[]> CreateAsync(NewReservation input, TimeSpan? cleaningDuration, CancellationToken ct = default);
	Task<Reservation?> UpdateAsync(int id, UpdatedReservation input, TimeSpan? cleaningDuration, CancellationToken ct = default);
	Task<bool> CancelAsync(int id, string updatedBy, DateTimeOffset updatedAt, CancellationToken ct = default);
}

public sealed record NewReservation(string FacilityId, ReservationType Type, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int? CustomerId, string? CustomerCaption, string UpdatedBy, DateTimeOffset UpdatedAt);
public sealed record UpdatedReservation(DateTimeOffset StartsAt, DateTimeOffset EndsAt, string UpdatedBy, DateTimeOffset UpdatedAt);