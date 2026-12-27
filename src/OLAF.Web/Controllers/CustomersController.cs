using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Customers;
using OLAF.Domain.Customers;
using OLAF.Web.Authorization;
using OLAF.Web.Models.Customers;

namespace OLAF.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.Manager)]
public sealed class CustomersController(ICustomerService customers) : Controller
{
	[HttpGet]
	public IActionResult Index(string? s, bool includeInactive = false)
		=> View(new CustomerDirectoryViewModel
		{
			SearchText = s,
			IncludeInactive = includeInactive
		});

	[HttpGet]
	public async Task<IActionResult> Directory(string? s, bool includeInactive, CancellationToken ct = default)
	{
		var model = new CustomerDirectoryViewModel
		{
			SearchText = s,
			IncludeInactive = includeInactive,
			Results = await customers.SearchAsync(s, includeInactive, ct)
		};

		return PartialView("_Directory", model);
	}

	[HttpGet]
	public async Task<IActionResult> Search(string? s, CancellationToken ct = default)
	{
		Customer[] results = await customers.SearchAsync(s, includeInactive: false, ct);
		return PartialView("_Search", results);
	}

	[HttpGet]
	public IActionResult New()
		=> PartialView("_New", new CustomerFormViewModel());

	[HttpPost]
	public async Task<IActionResult> Create(CustomerFormViewModel model, CancellationToken ct = default)
	{
		if (!ModelState.IsValid)
		{
			Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
			return PartialView("_New", model);
		}

		await customers.CreateAsync(CurrentUser(), model.DisplayCaption, model.Phone, model.Email, model.Notes, ct);

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customerSaved";
		return new EmptyResult();
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int id, string? s, bool includeInactive = false, CancellationToken ct = default)
	{
		var customer = await customers.GetByIdAsync(id, ct);
		if (customer is null) return NotFound();

		var model = new CustomerFormViewModel
		{
			CustomerId = customer.Id,
			FilterSearchText = s,
			FilterIncludeInactive = includeInactive,
			DisplayCaption = customer.DisplayCaption,
			Phone = customer.Phone,
			Email = customer.Email,
			Notes = customer.Notes
		};

		return PartialView("_Form", model);
	}

	[HttpPost]
	public async Task<IActionResult> Save(CustomerFormViewModel model, CancellationToken ct = default)
	{
		if (!ModelState.IsValid)
		{
			Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
			return PartialView("_Form", model);
		}

		if (model.CustomerId is not int id) return BadRequest();

		var updated = await customers.UpdateAsync(CurrentUser(), id, model.DisplayCaption, model.Phone, model.Email, model.Notes, ct);
		if (updated is null) return NotFound();

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customerSaved";
		return new EmptyResult();
	}

	[HttpPost]
	public async Task<IActionResult> SetActivation(int id, bool isActive, CancellationToken ct = default)
	{
		var customer = await customers.SetActiveAsync(id, isActive, CurrentUser(), ct);
		if (customer is null) return NotFound();

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customerActivationChanged";
		return new EmptyResult();
	}

	private string CurrentUser()
		=> User.FindFirstValue(ClaimTypes.NameIdentifier)
			?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}