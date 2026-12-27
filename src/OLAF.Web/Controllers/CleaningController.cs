using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Cleaning;
using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Application.Reservations;
using OLAF.Domain.Cleaning;
using OLAF.Domain.Reservations;
using OLAF.Web.Authorization;
using OLAF.Web.Models.Cleaning;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Web.Controllers;

[Authorize]
public sealed class CleaningController(ICleaningService cleaning, IReservationService reservations, IFacilityService facilities) : Controller
{
	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpGet]
	public async Task<IActionResult> Index(CancellationToken ct = default)
	{
		var workflows = await cleaning.GetStaffTasksAsync(CurrentUser(), ct);
		ViewBag.IsManagerPreview = User.IsInRole("Administrator") || User.IsInRole("RentalManager");
		return View(new CleaningIndexViewModel { Tasks = await BuildCardsAsync(workflows, ct) });
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpGet]
	public async Task<IActionResult> Details(int id, CancellationToken ct = default)
	{
		var workflow = await cleaning.GetByReservationIdAsync(id, ct);
		if (workflow is null) return NotFound();
		if (workflow.AssignedStaffId is not null && workflow.AssignedStaffId != CurrentUser()) return NotFound();
		if (workflow.Status == CleaningStatus.Approved || workflow.Status == CleaningStatus.ReadyForReview) return NotFound();
		var reservation = await reservations.GetByIdAsync(id, ct);
		var facility = reservation is null ? null : await facilities.GetByIdIncludingInactiveAsync(reservation.FacilityId, ct);
		if (reservation is null || facility is null || reservation.IsCancelled) return NotFound();
		var latestReview = workflow.Reviews.LastOrDefault();
		var steps = workflow.Steps
			.Where(x => workflow.Status != CleaningStatus.CorrectionRequested || x.IsCorrectionStep)
			.Select((step, index) => new CleaningStepViewModel
			{
				Step = step,
				InputIndex = index,
				PreviousPhotoDataUrl = latestReview?.Steps.FirstOrDefault(x => x.StepId == step.Id)?.PhotoDataUrl ?? (step.IsCorrectionStep ? step.PhotoDataUrl : null)
			}).ToArray();
		return View(new CleaningDetailsViewModel { Workflow = workflow, Reservation = reservation, Facility = facility, Steps = steps, IsCorrection = workflow.Status == CleaningStatus.CorrectionRequested });
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpPost]
	public async Task<IActionResult> Claim(int id, CancellationToken ct = default)
	{
		try { await cleaning.ClaimAsync(id, CurrentUser(), ct); return RedirectToAction(nameof(Details), new { id }); }
		catch (InvalidOperationException ex) { TempData["CleaningError"] = ex.Message; return RedirectToAction(nameof(Index)); }
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpPost]
	public async Task<IActionResult> SaveProgress(CleaningProgressInput input, CancellationToken ct = default)
	{
		try
		{
			var updates = input.Steps.Select(x => new CleaningStepUpdate(x.StepId, x.PhotoDataUrl, x.Comment)).ToArray();
			if (!await cleaning.SaveProgressAsync(input.ReservationId, CurrentUser(), updates, ct)) return NotFound();
			Response.StatusCode = StatusCodes.Status204NoContent;
			return new EmptyResult();
		}
		catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException) { return BadRequest(ex.Message); }
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpPost]
	public async Task<IActionResult> Submit(CleaningProgressInput input, CancellationToken ct = default)
	{
		try
		{
			var updates = input.Steps.Select(x => new CleaningStepUpdate(x.StepId, x.PhotoDataUrl, x.Comment)).ToArray();
			await cleaning.SaveProgressAsync(input.ReservationId, CurrentUser(), updates, ct);
			if (!await cleaning.SubmitAsync(input.ReservationId, CurrentUser(), ct)) return NotFound();
			Response.StatusCode = StatusCodes.Status204NoContent;
			return new EmptyResult();
		}
		catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException) { return BadRequest(ex.Message); }
	}

	[Authorize(Policy = AuthorizationPolicies.Manager)]
	[HttpGet]
	public async Task<IActionResult> Review(CancellationToken ct = default)
	{
		var workflows = await cleaning.GetReviewQueueAsync(ct);
		return View(new CleaningReviewQueueViewModel { Tasks = await BuildCardsAsync(workflows, ct) });
	}

	[Authorize(Policy = AuthorizationPolicies.Manager)]
	[HttpGet]
	public async Task<IActionResult> ReviewDetails(int id, CancellationToken ct = default)
	{
		var workflow = await cleaning.GetByReservationIdAsync(id, ct);
		if (workflow is null || workflow.Status != CleaningStatus.ReadyForReview) return NotFound();
		var reservation = await reservations.GetByIdAsync(id, ct);
		var facility = reservation is null ? null : await facilities.GetByIdIncludingInactiveAsync(reservation.FacilityId, ct);
		if (reservation is null || facility is null) return NotFound();
		return View(new CleaningReviewDetailsViewModel { Workflow = workflow, Reservation = reservation, Facility = facility });
	}

	[Authorize(Policy = AuthorizationPolicies.Manager)]
	[HttpPost]
	public async Task<IActionResult> Decide(int id, CleaningReviewInput input, CancellationToken ct = default)
	{
		try
		{
			if (!await cleaning.ReviewAsync(id, CurrentUser(), input.Approved, input.Comments, ct)) return NotFound();
			return RedirectToAction(nameof(Review));
		}
		catch (InvalidOperationException ex) { TempData["CleaningError"] = ex.Message; return RedirectToAction(nameof(ReviewDetails), new { id }); }
	}

	private async Task<CleaningTaskCardViewModel[]> BuildCardsAsync(CleaningWorkflow[] workflows, CancellationToken ct)
	{
		var cards = new System.Collections.Generic.List<CleaningTaskCardViewModel>();
		foreach (var workflow in workflows)
		{
			var reservation = await reservations.GetByIdAsync(workflow.ReservationId, ct);
			var facility = reservation is null ? null : await facilities.GetByIdIncludingInactiveAsync(reservation.FacilityId, ct);
			if (reservation is not null && facility is not null && !reservation.IsCancelled)
				cards.Add(new CleaningTaskCardViewModel { Workflow = workflow, Reservation = reservation, Facility = facility });
		}
		return cards.ToArray();
	}

	private string CurrentUser() => User.FindFirstValue(ClaimTypes.NameIdentifier)
		?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
