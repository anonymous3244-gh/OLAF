using OLAF.Domain.Cleaning;
using OLAF.Domain.Facilities;
using OLAF.Domain.Reservations;
using System.Collections.Generic;

namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningTaskCardViewModel
{
	public required CleaningWorkflow Workflow { get; init; }
	public required Reservation Reservation { get; init; }
	public required Facility Facility { get; init; }
}
public sealed class CleaningIndexViewModel { public required CleaningTaskCardViewModel[] Tasks { get; init; } }
public sealed class CleaningStepViewModel
{
	public required CleaningWorkflowStep Step { get; init; }
	public required int InputIndex { get; init; }
	public string? PreviousPhotoDataUrl { get; init; }
}
public sealed class CleaningDetailsViewModel
{
	public required CleaningWorkflow Workflow { get; init; }
	public required Reservation Reservation { get; init; }
	public required Facility Facility { get; init; }
	public required CleaningStepViewModel[] Steps { get; init; }
	public required bool IsCorrection { get; init; }
}
public sealed class CleaningReviewQueueViewModel { public required CleaningTaskCardViewModel[] Tasks { get; init; } }
public sealed class CleaningReviewDetailsViewModel
{
	public required CleaningWorkflow Workflow { get; init; }
	public required Reservation Reservation { get; init; }
	public required Facility Facility { get; init; }
}
public sealed class CleaningProgressInput
{
	public int ReservationId { get; set; }
	public List<CleaningStepInput> Steps { get; set; } = new();
}
public sealed class CleaningStepInput
{
	public string StepId { get; set; } = string.Empty;
	public string? PhotoDataUrl { get; set; }
	public string? Comment { get; set; }
}
public sealed class CleaningReviewInput
{
	public bool Approved { get; set; }
	public Dictionary<string, string> Comments { get; set; } = new();
}