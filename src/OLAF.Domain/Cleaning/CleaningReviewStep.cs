namespace OLAF.Domain.Cleaning;

public sealed record CleaningReviewStep(
	string StepId,
	string Title,
	string? PhotoDataUrl,
	string? StaffComment,
	string? ReviewComment);