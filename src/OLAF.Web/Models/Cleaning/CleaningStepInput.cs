namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningStepInput
{
	public string StepId { get; set; } = string.Empty;
	public string? PhotoDataUrl { get; set; }
	public string? Comment { get; set; }
}