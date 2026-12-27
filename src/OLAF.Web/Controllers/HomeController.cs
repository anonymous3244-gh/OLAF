using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Authorization;
using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Application.Reservations;
using OLAF.Domain.Reservations;
using OLAF.Web.Authorization;
using OLAF.Web.Models.Calendar;

namespace OLAF.Web.Controllers;

[Authorize]
public sealed class HomeController(IFacilityService facilities, IReservationService reservations) : Controller
{
	[HttpGet]
	public async Task<IActionResult> Index(DateTime? date, string? facilityId, CancellationToken ct = default)
	{
		if (User.IsInRole(ApplicationRoles.CleaningStaff)) return RedirectToAction("Index", "Cleaning");
		if (!User.IsInRole(ApplicationRoles.Administrator) && !User.IsInRole(ApplicationRoles.RentalManager)) return Forbid();
		var selectedDate = (date ?? DateTime.Today).Date;
		var activeFacilities = await facilities.GetActiveAsync(ct);
		if (activeFacilities.Length == 0)
			return View(new CalendarViewModel { Facilities = activeFacilities, Reservations = Array.Empty<Reservation>(), SelectedFacilityId = string.Empty, WeekStart = StartOfWeek(selectedDate), SelectedDate = selectedDate });
		var selected = activeFacilities.FirstOrDefault(x => x.Id == facilityId) ?? activeFacilities[0];
		return View(await BuildCalendarAsync(selectedDate, selected.Id, false, ct));
	}

	[Authorize(Policy = AuthorizationPolicies.Manager)]
	[HttpGet]
	public async Task<IActionResult> Calendar(DateTime date, string facilityId, bool includeCancelled = false, CancellationToken ct = default)
		=> PartialView("_CalendarGrid", await BuildCalendarAsync(date, facilityId, includeCancelled, ct));

	[AllowAnonymous]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	[IgnoreAntiforgeryToken]
	public IActionResult Error()
	{
		ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
		return View();
	}

	[HttpGet]
	public IActionResult Privacy() => View();

	private async Task<CalendarViewModel> BuildCalendarAsync(DateTime date, string facilityId, bool includeCancelled, CancellationToken ct)
	{
		var activeFacilities = await facilities.GetActiveAsync(ct);
		var selected = activeFacilities.FirstOrDefault(x => x.Id == facilityId) ?? activeFacilities.FirstOrDefault();
		var selectedDate = date.Date;
		var weekStart = StartOfWeek(selectedDate);
		var localFrom = new DateTimeOffset(DateTime.SpecifyKind(weekStart, DateTimeKind.Local)).ToUniversalTime();
		var localTo = new DateTimeOffset(DateTime.SpecifyKind(weekStart.AddDays(7), DateTimeKind.Local)).ToUniversalTime();
		var items = selected is null ? Array.Empty<Reservation>() : await reservations.GetCalendarAsync(localFrom, localTo, selected.Id, includeCancelled, ct);
		return new CalendarViewModel { Facilities = activeFacilities, Reservations = items, SelectedFacilityId = selected?.Id ?? string.Empty, WeekStart = weekStart, SelectedDate = selectedDate, IncludeCancelled = includeCancelled };
	}

	private static DateTime StartOfWeek(DateTime date) => date.Date.AddDays(-((int)date.DayOfWeek + 6) % 7);
}