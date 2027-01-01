using System;
using System.Collections.Generic;

namespace OLAF.Domain.Cleaning;

public sealed record CleaningReview(
	string Outcome,
	string ReviewerId,
	DateTimeOffset ReviewedAt,
	IReadOnlyList<CleaningReviewStep> Steps);