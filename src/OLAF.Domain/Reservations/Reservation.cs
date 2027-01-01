using System;

namespace OLAF.Domain.Reservations;

public sealed class Reservation
{
	public Reservation(int id, string facilityId, ReservationType type, DateTimeOffset startsAt, DateTimeOffset endsAt,
		int? customerId, string? customerCaption, int? associatedCleaningId, bool isCancelled, string updatedBy, DateTimeOffset updatedAt)
	{
		if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
		if (string.IsNullOrWhiteSpace(facilityId)) throw new ArgumentException("A facility is required.", nameof(facilityId));
		if (endsAt <= startsAt) throw new ArgumentException("The end must be later than the start.");
		if (type == ReservationType.Customer && (!customerId.HasValue || string.IsNullOrWhiteSpace(customerCaption)))
			throw new ArgumentException("A customer reservation requires a customer.");
		Id = id;
		FacilityId = facilityId;
		Type = type;
		StartsAt = startsAt.ToUniversalTime();
		EndsAt = endsAt.ToUniversalTime();
		CustomerId = customerId;
		CustomerCaption = customerCaption;
		AssociatedCleaningId = associatedCleaningId;
		IsCancelled = isCancelled;
		UpdatedBy = string.IsNullOrWhiteSpace(updatedBy) ? throw new ArgumentException("The user is required.", nameof(updatedBy)) : updatedBy;
		UpdatedAt = updatedAt.ToUniversalTime();
	}

	public int Id { get; }
	public string FacilityId { get; }
	public ReservationType Type { get; }
	public DateTimeOffset StartsAt { get; private set; }
	public DateTimeOffset EndsAt { get; private set; }
	public int? CustomerId { get; }
	public string? CustomerCaption { get; }
	public int? AssociatedCleaningId { get; }
	public bool IsCancelled { get; private set; }
	public string UpdatedBy { get; private set; }
	public DateTimeOffset UpdatedAt { get; private set; }

	public Reservation Update(DateTimeOffset startsAt, DateTimeOffset endsAt, string updatedBy, DateTimeOffset updatedAt)
	{
		if (endsAt <= startsAt) throw new ArgumentException("The end must be later than the start.");
		if (string.IsNullOrWhiteSpace(updatedBy)) throw new ArgumentException("The user is required.", nameof(updatedBy));
		StartsAt = startsAt.ToUniversalTime();
		EndsAt = endsAt.ToUniversalTime();
		UpdatedBy = updatedBy;
		UpdatedAt = updatedAt.ToUniversalTime();
		return this;
	}

	public Reservation Cancel(string updatedBy, DateTimeOffset updatedAt)
	{
		if (IsCancelled) return this;
		if (string.IsNullOrWhiteSpace(updatedBy)) throw new ArgumentException("The user is required.", nameof(updatedBy));
		IsCancelled = true;
		UpdatedBy = updatedBy;
		UpdatedAt = updatedAt.ToUniversalTime();
		return this;
	}
}