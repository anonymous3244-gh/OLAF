namespace OLAF.Domain.Cleaning;

public sealed record CleaningStepUpdate(string StepId, string? PhotoDataUrl, string? Comment);