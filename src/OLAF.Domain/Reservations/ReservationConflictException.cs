using System;

namespace OLAF.Domain.Reservations;

public sealed class ReservationConflictException(Reservation conflict) : Exception("The selected time conflicts with another reservation.")
{
	public Reservation Conflict { get; } = conflict;
}