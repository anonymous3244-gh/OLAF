using OLAF.Domain.Cleaning;

namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningStepViewModel
{
	public required CleaningWorkflowStep Step { get; init; }
	public required int InputIndex { get; init; }
	public string? PreviousPhotoDataUrl { get; init; }
}