using OLAF.Domain.Cleaning;
using OLAF.Domain.Facilities;
using OLAF.Domain.Reservations;

namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningReviewDetailsViewModel
{
	public required CleaningWorkflow Workflow { get; init; }
	public required Reservation Reservation { get; init; }
	public required Facility Facility { get; init; }
}