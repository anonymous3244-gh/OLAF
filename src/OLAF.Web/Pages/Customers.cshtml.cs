using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OLAF.Contracts.Application.Customers;
using OLAF.Domain.Customers;
using OLAF.Web.Authorization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Web.Pages;

[Authorize(Policy = AuthorizationPolicies.Manager)]
public sealed class CustomersModel(ICustomerService customers) : PageModel
{
	public string? SearchText { get; private set; }
	public bool IncludeInactive { get; private set; }
	public Customer[] Results { get; private set; } = Array.Empty<Customer>();

	[BindProperty]
	public int? CustomerId { get; set; }

	[BindProperty]
	[Required(ErrorMessage = "A customer display caption is required.")]
	[StringLength(120)]
	public string DisplayCaption { get; set; } = string.Empty;

	[BindProperty]
	public string? Phone { get; set; }

	[BindProperty]
	public string? Email { get; set; }

	[BindProperty]
	public string? Notes { get; set; }

	[BindProperty]
	public string ReturnTo { get; set; } = "reservation";

	[BindProperty]
	public string? FilterSearchText { get; set; }

	[BindProperty]
	public bool FilterIncludeInactive { get; set; }

	public void OnGet(string? s, bool includeInactive)
	{
		SearchText = s;
		IncludeInactive = includeInactive;
	}

	public async Task<IActionResult> OnGetDirectoryAsync(string? s, bool includeInactive, CancellationToken ct = default)
	{
		SearchText = s;
		IncludeInactive = includeInactive;
		Results = await customers.SearchAsync(s, includeInactive, ct);
		return Partial("~/Pages/Customers/_Directory.cshtml", this);
	}

	public async Task<IActionResult> OnGetSearchAsync(string? s, CancellationToken ct = default)
	{
		Results = await customers.SearchAsync(s, includeInactive: false, ct);
		return Partial("~/Pages/Customers/_Search.cshtml", Results);
	}

	public IActionResult OnGetNew(string? returnTo)
	{
		ReturnTo = returnTo == "directory" ? "directory" : "reservation";
		CustomerId = null;
		DisplayCaption = string.Empty;
		Phone = null;
		Email = null;
		Notes = null;
		ModelState.Clear();
		return NewPartial();
	}

	public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct = default)
	{
		ReturnTo = ReturnTo == "directory" ? "directory" : "reservation";
		if (!ModelState.IsValid)
		{
			Response.Headers["HX-Retarget"] = "#customerDialogContent form";
			Response.Headers["HX-Reswap"] = "outerHTML";
			return NewPartial();
		}

		var customer = await customers.CreateAsync(
			new CreateCustomerInput(DisplayCaption, Phone, Email, Notes),
			CurrentUser(),
			ct);

		if (ReturnTo == "directory")
		{
			Response.StatusCode = StatusCodes.Status204NoContent;
			Response.Headers["HX-Reswap"] = "none";
			Response.Headers["HX-Trigger"] = "customerSaved, customersRefresh";
			return new EmptyResult();
		}

		return Partial("~/Pages/Customers/_CustomerPickerOption.cshtml", customer);
	}

	public async Task<IActionResult> OnGetEditAsync(int id, string? s, bool includeInactive, CancellationToken ct = default)
	{
		SearchText = s;
		IncludeInactive = includeInactive;
		var customer = await customers.GetByIdAsync(id, ct);
		if (customer is null) return NotFound();

		CustomerId = customer.Id;
		FilterSearchText = s;
		FilterIncludeInactive = includeInactive;
		DisplayCaption = customer.DisplayCaption;
		Phone = customer.Phone;
		Email = customer.Email;
		Notes = customer.Notes;
		return EditorPartial();
	}

	public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct = default)
	{
		if (!ModelState.IsValid)
		{
			Response.Headers["HX-Retarget"] = "#customerDialogContent form";
			Response.Headers["HX-Reswap"] = "outerHTML";
			return EditorPartial();
		}

		if (CustomerId is not int id) return BadRequest();

		var updated = await customers.UpdateAsync(
			id,
			new UpdateCustomerInput(DisplayCaption, Phone, Email, Notes),
			CurrentUser(),
			ct);

		if (updated is null) return NotFound();

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customerSaved, customersRefresh";
		return new EmptyResult();
	}

	public async Task<IActionResult> OnPostSetActivationAsync(int id, bool isActive, CancellationToken ct = default)
	{
		var customer = await customers.SetActiveAsync(id, isActive, CurrentUser(), ct);
		if (customer is null) return NotFound();

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customersRefresh";
		return new EmptyResult();
	}

	private string CurrentUser()
		=> User.FindFirstValue(ClaimTypes.NameIdentifier)
			?? throw new InvalidOperationException("The authenticated user identifier is missing.");

	private PartialViewResult EditorPartial()
		=> Partial("~/Pages/Customers/_Form.cshtml", this);

	private PartialViewResult NewPartial()
		=> Partial("~/Pages/Customers/_New.cshtml", this);

	private PartialViewResult Partial(string viewName, object model)
		=> new()
		{
			ViewName = viewName,
			ViewData = new ViewDataDictionary(ViewData) { Model = model }
		};
}
