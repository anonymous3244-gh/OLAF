using System;
using System.Collections.Generic;

namespace OLAF.Domain.Cleaning;

public sealed class CleaningWorkflowStep(CleaningChecklistTemplateItem template)
{
	private readonly List<string> _previousPhotos = new();
	public string Id { get; } = template.Id;
	public string Title { get; } = template.Title;
	public string ReferencePhoto { get; } = template.ReferencePhoto;
	public string Instructions => string.Empty;
	public string ReferenceImagePath => ReferencePhoto;
	public int SortOrder { get; } = template.SortOrder;
	public string? PhotoDataUrl { get; private set; }
	public string? StaffComment { get; private set; }
	public string? ReviewComment { get; private set; }
	public bool RequiresCorrection { get; private set; }
	public bool IsCorrectionStep { get; private set; }
	public IReadOnlyList<string> PreviousPhotos => _previousPhotos;

	internal void Save(string? photoDataUrl, string? comment)
	{
		if (!string.IsNullOrWhiteSpace(photoDataUrl))
		{
			if (!photoDataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
				throw new ArgumentException("Capture a photo using the camera.");
			if (photoDataUrl.Length > 8_000_000)
				throw new ArgumentException("The captured photo is too large. Please retake it.");

			if (PhotoDataUrl is not null && PhotoDataUrl != photoDataUrl)
			{
				_previousPhotos.Add(PhotoDataUrl);
			}

			PhotoDataUrl = photoDataUrl;
			RequiresCorrection = false;
		}

		StaffComment = comment?.Trim();
	}

	internal void RequestCorrection(string comment)
	{
		ReviewComment = comment;
		RequiresCorrection = true;
		IsCorrectionStep = true;
	}

	internal void ClearReviewComment()
	{
		ReviewComment = null;
		IsCorrectionStep = false;
	}
}