namespace OLAF.Domain.Cleaning;

public enum CleaningStatus
{
	Pending,
	ReadyForReview,
	InReview,
	CorrectionRequested,
	Approved,
}