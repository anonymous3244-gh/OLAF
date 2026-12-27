using OLAF.Domain.Facilities;
using OLAF.Domain.Reservations;
using System;

namespace OLAF.Web.Models.Calendar;

public sealed class CalendarViewModel
{
	public required Facility[] Facilities { get; init; }
	public required Reservation[] Reservations { get; init; }
	public required string SelectedFacilityId { get; init; }
	public required DateTime WeekStart { get; init; }
	public required DateTime SelectedDate { get; init; }
	public bool IncludeCancelled { get; init; }
}