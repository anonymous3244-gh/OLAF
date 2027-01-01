using OLAF.Domain.Facilities;
using OLAF.Domain.Reservations;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OLAF.Domain.Cleaning;

public class CleaningWorkflow
{
	public CleaningWorkflow(int reservationId, string facilityId, DateTimeOffset startsAt, DateTimeOffset endsAt, IEnumerable<CleaningChecklistTemplateItem> checklist)
	{
		if (reservationId <= 0) throw new ArgumentOutOfRangeException(nameof(reservationId));
		if (string.IsNullOrWhiteSpace(facilityId)) throw new ArgumentException("A facility is required.", nameof(facilityId));

		ReservationId = reservationId;
		FacilityId = facilityId;
		StartsAt = startsAt;
		EndsAt = endsAt;

		_steps = checklist
			.OrderBy(x => x.SortOrder)
			.Select(x => new CleaningWorkflowStep(x))
			.ToList();
		if (_steps.Count == 0) throw new ArgumentException("A unit cleaning checklist cannot be empty.", nameof(checklist));
	}

	private readonly List<CleaningWorkflowStep> _steps;
	private readonly List<CleaningReview> _reviews = new();

	public int ReservationId { get; }
	public Reservation Reservation { get; private set; } = null!;
	public string FacilityId { get; }
	public Facility Facility { get; private set; } = null!;
	public DateTimeOffset StartsAt { get; }
	public DateTimeOffset EndsAt { get; }
	public string? AssignedStaffId { get; private set; }
	public CleaningStatus Status { get; private set; } = CleaningStatus.Pending;
	public IReadOnlyList<CleaningWorkflowStep> Steps => _steps;
	public IReadOnlyList<CleaningReview> Reviews => _reviews;
	public bool IsAvailableToStaff => Status == CleaningStatus.Pending && AssignedStaffId is null;

	internal void AttachRelatedEntities(Reservation reservation, Facility facility)
	{
		if (reservation is null) throw new ArgumentNullException(nameof(reservation));
		if (facility is null) throw new ArgumentNullException(nameof(facility));
		if (reservation.Id != ReservationId) throw new ArgumentException("The reservation does not belong to this workflow.", nameof(reservation));
		if (reservation.FacilityId != FacilityId || facility.Id != FacilityId)
			throw new ArgumentException("The facility does not belong to this workflow.", nameof(facility));

		Reservation = reservation;
		Facility = facility;
	}

	public void Claim(string staffId)
	{
		if (!IsAvailableToStaff) throw new InvalidOperationException("This cleaning task is no longer available.");
		if (string.IsNullOrWhiteSpace(staffId)) throw new ArgumentException("A staff member is required.", nameof(staffId));

		AssignedStaffId = staffId;
	}

	public void SaveProgress(string staffId, IEnumerable<CleaningStepUpdate> updates)
	{
		EnsureAssignedStaff(staffId);
		if (Status != CleaningStatus.Pending && Status != CleaningStatus.CorrectionRequested)
			throw new InvalidOperationException("This cleaning task cannot be edited in its current state.");

		foreach (var update in updates)
		{
			var step = _steps.FirstOrDefault(x => x.Id == update.StepId);
			if (step is null) throw new ArgumentException("The checklist item does not exist.");
			if (Status == CleaningStatus.CorrectionRequested && !step.IsCorrectionStep) continue;
			step.Save(update.PhotoDataUrl, update.Comment);
		}
	}

	public void Submit(string staffId)
	{
		EnsureAssignedStaff(staffId);
		if (Status != CleaningStatus.Pending && Status != CleaningStatus.CorrectionRequested)
			throw new InvalidOperationException("This cleaning task cannot be submitted in its current state.");
		if (_steps.Any(x => x.PhotoDataUrl is null || x.RequiresCorrection))
			throw new InvalidOperationException("Capture a new photo for every outstanding checklist item before submitting.");

		foreach (var step in _steps)
		{
			step.ClearReviewComment();
		}

		Status = CleaningStatus.ReadyForReview;
	}

	public void Review(string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, DateTimeOffset reviewedAt)
	{
		if (Status != CleaningStatus.ReadyForReview)
			throw new InvalidOperationException("This cleaning task is not awaiting review.");

		var actionable = comments
			.Where(x => !string.IsNullOrWhiteSpace(x.Value))
			.ToDictionary(x => x.Key, x => x.Value.Trim());
		if (!approved && actionable.Count == 0)
			throw new InvalidOperationException("Add at least one checklist comment when requesting corrections.");
		if (actionable.Keys.Any(id => _steps.All(x => x.Id != id)))
			throw new ArgumentException("A review comment refers to an unknown checklist item.");

		var snapshots = _steps
			.Select(step => new CleaningReviewStep(step.Id, step.Title, step.PhotoDataUrl, step.StaffComment, actionable.GetValueOrDefault(step.Id)))
			.ToArray();

		_reviews.Add(new CleaningReview(approved ? "Approved" : "CorrectionRequested", reviewerId, reviewedAt, snapshots));
		if (approved)
		{
			Status = CleaningStatus.Approved;
			return;
		}

		foreach (var step in _steps)
		{
			if (actionable.TryGetValue(step.Id, out var comment))
			{
				step.RequestCorrection(comment);
			}
		}

		Status = CleaningStatus.CorrectionRequested;
	}

	private void EnsureAssignedStaff(string staffId)
	{
		if (AssignedStaffId != staffId) throw new InvalidOperationException("This task is not assigned to you.");
	}
}
