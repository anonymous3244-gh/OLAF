using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Customers;
using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Application.Reservations;
using OLAF.Domain.Reservations;
using OLAF.Web.Authorization;
using OLAF.Web.Models.Calendar;

namespace OLAF.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.Manager)]
public sealed class ReservationsController(IReservationService reservations, IFacilityService facilities, ICustomerService customers) : Controller
{
	[HttpGet]
	public async Task<IActionResult> New(string facilityId, DateTime start, DateTime end, CancellationToken ct = default)
	{
		var facility = await facilities.GetByIdAsync(facilityId, ct);
		if (facility is null) return NotFound();
		return PartialView("_ReservationForm", new ReservationFormViewModel { FacilityId = facility.Id, Start = DateTime.SpecifyKind(start, DateTimeKind.Local), End = DateTime.SpecifyKind(end, DateTimeKind.Local) });
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
	{
		var item = await reservations.GetByIdAsync(id, ct);
		if (item is null || item.IsCancelled) return NotFound();
		return PartialView("_ReservationForm", new ReservationFormViewModel { ReservationId = item.Id, FacilityId = item.FacilityId, Type = item.Type.ToString(), CustomerId = item.CustomerId, CustomerCaption = item.CustomerCaption, Start = item.StartsAt.ToLocalTime().DateTime, End = item.EndsAt.ToLocalTime().DateTime });
	}

	[HttpPost]
	public async Task<IActionResult> Save(ReservationFormViewModel model, CancellationToken ct = default)
	{
		if (model.End <= model.Start) ModelState.AddModelError(nameof(model.End), "The end must be later than the start.");
		if (!ModelState.IsValid)
		{
			Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
			return PartialView("_ReservationForm", model);
		}

		try
		{
			var start = new DateTimeOffset(DateTime.SpecifyKind(model.Start, DateTimeKind.Local)).ToUniversalTime();
			var end = new DateTimeOffset(DateTime.SpecifyKind(model.End, DateTimeKind.Local)).ToUniversalTime();
			if (model.ReservationId.HasValue)
			{
				if (await reservations.UpdateAsync(CurrentUser(), model.ReservationId.Value, start, end, ct) is null) return NotFound();
			}
			else
				await reservations.CreateAsync(CurrentUser(), model.FacilityId, Enum.Parse<ReservationType>(model.Type, true), start, end, model.CustomerId, ct);
		}
		catch (Exception ex) when (ex is InvalidOperationException || ex is ReservationConflictException || ex is ArgumentException)
		{
			ModelState.AddModelError(string.Empty, ex is ReservationConflictException ? "This time conflicts with another reservation." : ex.Message);
			Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
			return PartialView("_ReservationForm", model);
		}

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "reservationSaved";
		return new EmptyResult();
	}

	[HttpPost]
	public async Task<IActionResult> Cancel(int id, CancellationToken ct = default)
	{
		if (!await reservations.CancelAsync(CurrentUser(), id, ct)) return NotFound();
		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "reservationSaved";
		return new EmptyResult();
	}

	[HttpGet]
	public async Task<IActionResult> Availability(string facilityId, DateTime start, DateTime end, int? excludingId, CancellationToken ct = default)
	{
		if (end <= start) return Content("Invalid time range.");
		var from = new DateTimeOffset(DateTime.SpecifyKind(start, DateTimeKind.Local)).ToUniversalTime();
		var to = new DateTimeOffset(DateTime.SpecifyKind(end, DateTimeKind.Local)).ToUniversalTime();
		var conflict = await reservations.CheckAvailabilityAsync(facilityId, from, to, excludingId, ct);
		return Content(conflict is null ? "available" : "conflict");
	}

	private string CurrentUser() => User.FindFirstValue(ClaimTypes.NameIdentifier)
		?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}