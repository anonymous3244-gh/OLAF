using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Cleaning;
using OLAF.Domain.Cleaning;
using OLAF.Web.Authorization;
using OLAF.Web.Extensions;
using OLAF.Web.Models.Cleaning;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Web.Controllers;

[Authorize]
public sealed class CleaningController(ICleaningService cleaning) : Controller
{
	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpGet]
	public async Task<IActionResult> Index(CancellationToken ct = default)
	{
		var workflows = await cleaning.GetStaffTasksAsync(User.GetNameIdentifier(), ct);
		ViewBag.IsManagerPreview = User.IsInRole("Administrator") || User.IsInRole("RentalManager");

		return View(CleaningIndexViewModel.FromWorkflows(workflows));
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpGet]
	public async Task<IActionResult> Details(int id, CancellationToken ct = default)
	{
		var workflow = await cleaning.GetByReservationIdAsync(id, ct);
		if (workflow is null || workflow.Reservation.IsCancelled) return NotFound();
		if (workflow.AssignedStaffId is not null && workflow.AssignedStaffId != User.GetNameIdentifier()) return NotFound();
		if (workflow.Status == CleaningStatus.Approved || workflow.Status == CleaningStatus.ReadyForReview) return NotFound();

		var latestReview = workflow.Reviews.LastOrDefault();
		var steps = workflow.Steps
			.Where(x => workflow.Status != CleaningStatus.CorrectionRequested || x.IsCorrectionStep)
			.Select((step, index) => new CleaningStepViewModel
			{
				Step = step,
				InputIndex = index,
				PreviousPhotoDataUrl = latestReview?.Steps.FirstOrDefault(x => x.StepId == step.Id)?.PhotoDataUrl ?? (step.IsCorrectionStep ? step.PhotoDataUrl : null)
			}).ToArray();

		return View(new CleaningDetailsViewModel
		{
			Workflow = workflow,
			Reservation = workflow.Reservation,
			Facility = workflow.Facility,
			Steps = steps,
			IsCorrection = workflow.Status == CleaningStatus.CorrectionRequested
		});
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpPost]
	public async Task<IActionResult> Claim(int id, CancellationToken ct = default)
	{
		try
		{
			await cleaning.ClaimAsync(id, User.GetNameIdentifier(), ct);
			return RedirectToAction(nameof(Details), new { id });
		}
		catch (InvalidOperationException ex)
		{
			TempData["CleaningError"] = ex.Message;
			return RedirectToAction(nameof(Index));
		}
	}

	[Authorize(Policy = AuthorizationPolicies.CleaningStaffOrManager)]
	[HttpPost]
	public async Task<IActionResult> SaveProgress(CleaningProgressInput input, CancellationToken ct = default)
	{
		try
		{
			var updates = input.Steps.Select(x => new CleaningStepUpdate(x.StepId, x.PhotoDataUrl, x.Comment)).ToArray();
			if (!await cleaning.SaveProgressAsync(input.ReservationId, User.GetNameIdentifier(), updates, ct)) return NotFound();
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
			var currentUser = User.GetNameIdentifier();
			var updates = input.Steps.Select(x => new CleaningStepUpdate(x.StepId, x.PhotoDataUrl, x.Comment)).ToArray();
			await cleaning.SaveProgressAsync(input.ReservationId, currentUser, updates, ct);
			if (!await cleaning.SubmitAsync(input.ReservationId, currentUser, ct)) return NotFound();
			Response.StatusCode = StatusCodes.Status204NoContent;
			return new EmptyResult();
		}
		catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException) { return BadRequest(ex.Message); }
	}
}