using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Cleaning;
using OLAF.Domain.Cleaning;
using OLAF.Web.Authorization;
using OLAF.Web.Extensions;
using OLAF.Web.Models.Cleaning;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.Manager)]
public sealed class CleaningReviewController(ICleaningService cleaning) : Controller
{
	[HttpGet]
	public async Task<IActionResult> Review(CancellationToken ct = default)
	{
		var workflows = await cleaning.GetReviewQueueAsync(ct);
		return View(CleaningReviewQueueViewModel.FromWorkflows(workflows));
	}

	[HttpGet]
	public async Task<IActionResult> ReviewDetails(int id, CancellationToken ct = default)
	{
		var workflow = await cleaning.GetByReservationIdAsync(id, ct);
		if (workflow is null || workflow.Status != CleaningStatus.ReadyForReview || workflow.Reservation.IsCancelled) return NotFound();

		return View(new CleaningReviewDetailsViewModel
		{
			Workflow = workflow,
			Reservation = workflow.Reservation,
			Facility = workflow.Facility
		});
	}

	[HttpPost]
	public async Task<IActionResult> Decide(int id, CleaningReviewInput input, CancellationToken ct = default)
	{
		try
		{
			if (!await cleaning.ReviewAsync(id, User.GetNameIdentifier(), input.Approved, input.Comments, ct)) return NotFound();
			return RedirectToAction(nameof(Review));
		}
		catch (InvalidOperationException ex)
		{
			TempData["CleaningError"] = ex.Message;
			return RedirectToAction(nameof(ReviewDetails), new { id });
		}
	}
}