using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OLAF.Contracts.Application.Customers;
using OLAF.Domain.Customers;
using OLAF.Web.Authorization;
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
	public string? FilterSearchText { get; set; }

	[BindProperty]
	public bool FilterIncludeInactive { get; set; }

	public void OnGet(string? s, bool includeInactive)
	{
		SearchText = s;
		IncludeInactive = includeInactive;
	}

	public IActionResult OnGetCreate(string? s, bool includeInactive)
	{
		SearchText = s;
		IncludeInactive = includeInactive;
		ResetEditor();
		Response.Headers["HX-Trigger-After-Swap"] = "customerEditorLoaded";
		return EditorPartial();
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
		Response.Headers["HX-Trigger-After-Swap"] = "customerEditorLoaded";
		return EditorPartial();
	}

	public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct = default)
	{
		if (!ModelState.IsValid)
		{
			Response.Headers["HX-Retarget"] = "#customerManagementContent form";
			Response.Headers["HX-Reswap"] = "outerHTML";
			return EditorPartial();
		}

		var updatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier)
			?? throw new System.InvalidOperationException("The authenticated user identifier is missing.");

		if (CustomerId is int id)
		{
			var updated = await customers.UpdateAsync(
				id,
				new UpdateCustomerInput(DisplayCaption, Phone, Email, Notes),
				updatedBy,
				ct);

			if (updated is null) return NotFound();
		}
		else
		{
			await customers.CreateAsync(
				new CreateCustomerInput(DisplayCaption, Phone, Email, Notes),
				updatedBy,
				ct);
		}

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customerSaved, customersRefresh";
		return new EmptyResult();
	}

	public async Task<IActionResult> OnPostSetActivationAsync(int id, bool isActive, CancellationToken ct = default)
	{
		var updatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier)
			?? throw new System.InvalidOperationException("The authenticated user identifier is missing.");

		var customer = await customers.SetActiveAsync(id, isActive, updatedBy, ct);
		if (customer is null) return NotFound();

		Response.StatusCode = StatusCodes.Status204NoContent;
		Response.Headers["HX-Trigger"] = "customersRefresh";
		return new EmptyResult();
	}

	private void ResetEditor()
	{
		CustomerId = null;
		DisplayCaption = string.Empty;
		Phone = null;
		Email = null;
		Notes = null;
		FilterSearchText = SearchText;
		FilterIncludeInactive = IncludeInactive;
	}

	private PartialViewResult EditorPartial()
		=> Partial("~/Pages/Shared/_CustomerForm.cshtml", this);

	private PartialViewResult Partial(string viewName, object model)
		=> new()
		{
			ViewName = viewName,
			ViewData = new ViewDataDictionary(ViewData) { Model = model }
		};
}
