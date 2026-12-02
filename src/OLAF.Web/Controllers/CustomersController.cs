using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OLAF.Contracts.Application.Customers;
using OLAF.Domain.Customers;
using OLAF.Web.Authorization;
using OLAF.Web.Htmx;
using System;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Web.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Manager)]
[Route("api/v1/customers")]
public sealed class CustomersController(
	ICustomerService customerService,
	IAntiforgery antiforgery,
	IOptions<JsonOptions> jsonOptions) : Controller
{
	[HttpGet]
	[CanReturnHtmx]
	public async Task<ActionResult<CustomerSearchResponse>> Search(
		[FromQuery(Name = "s")] string? searchText,
		[FromQuery] bool includeInactive = false,
		CancellationToken ct = default)
	{
		var customers = await SearchCustomersAsync(searchText, includeInactive, ct);

		return new CustomerSearchResponse(customers);
	}

	[HttpGet("directory")]
	[CanReturnHtmx]
	public async Task<ActionResult<CustomerDirectoryResponse>> Directory(
		[FromQuery(Name = "s")] string? searchText,
		[FromQuery] bool includeInactive = false,
		CancellationToken ct = default)
	{
		var customers = await SearchCustomersAsync(searchText, includeInactive, ct);

		return new CustomerDirectoryResponse(customers, searchText, includeInactive);
	}

	[HttpGet("{id:int}")]
	[CanReturnHtmx]
	public async Task<ActionResult<CustomerResponse>> Get(int id, CancellationToken ct = default)
	{
		var customer = await customerService.GetByIdAsync(id, ct);

		return customer is null
			? NotFound()
			: CustomerResponse.From(customer);
	}

	[HttpGet("new")]
	[CanReturnHtmx]
	public ActionResult<CustomerCreateFormModel> New([FromQuery] string? returnTo = null)
		=> new CustomerCreateFormModel(returnTo == "directory" ? "directory" : "reservation");

	[HttpPost]
	[CanReturnHtmx]
	public async Task<ActionResult<CustomerResponse>> Create(CancellationToken ct = default)
	{
		CustomerCreateRequest? request;
		var returnTo = "reservation";

		if (Request.HasFormContentType)
		{
			try
			{
				await antiforgery.ValidateRequestAsync(HttpContext);
			}
			catch (AntiforgeryValidationException)
			{
				return BadRequest();
			}

			var form = await Request.ReadFormAsync(ct);
			returnTo = form["returnTo"] == "directory" ? "directory" : "reservation";
			request = new CustomerCreateRequest(
				form["displayCaption"].ToString(),
				form["phone"].ToString(),
				form["email"].ToString(),
				form["notes"].ToString());
		}
		else if (Request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true)
		{
			try
			{
				request = await JsonSerializer.DeserializeAsync<CustomerCreateRequest>(
					Request.Body,
					jsonOptions.Value.JsonSerializerOptions,
					ct);
			}
			catch (JsonException)
			{
				return BadRequest();
			}
		}
		else
		{
			return StatusCode(StatusCodes.Status415UnsupportedMediaType);
		}

		if (request is null || string.IsNullOrWhiteSpace(request.DisplayCaption))
		{
			ModelState.AddModelError(nameof(CustomerCreateRequest.DisplayCaption), "A customer display caption is required.");
			return ValidationProblem(ModelState);
		}

		var customer = await CreateCustomerAsync(request, ct);

		if (Request.Headers.ContainsKey("HX-Request") && returnTo == "directory")
		{
			Response.Headers["HX-Reswap"] = "none";
			Response.Headers["HX-Trigger"] = "customerSaved, customersRefresh";
		}

		return CustomerResponse.From(customer);
	}


	[HttpPut("{id:int}")]
	public async Task<ActionResult<CustomerResponse>> Update(int id, [FromBody] CustomerUpdateRequest request, CancellationToken ct = default)
	{
		if (string.IsNullOrWhiteSpace(request.DisplayCaption))
		{
			ModelState.AddModelError(nameof(request.DisplayCaption), "A customer display caption is required.");
			return ValidationProblem(ModelState);
		}

		var customer = await customerService.UpdateAsync(
			id,
			new UpdateCustomerInput(request.DisplayCaption, request.Phone, request.Email, request.Notes),
			CurrentUser(),
			ct);

		return customer is null
			? NotFound()
			: CustomerResponse.From(customer);
	}

	[HttpPut("{id:int}/activation")]
	public async Task<ActionResult<CustomerResponse>> SetActivation(int id, [FromBody] CustomerActivationRequest request, CancellationToken ct = default)
	{
		if (request.IsActive is null)
		{
			ModelState.AddModelError(nameof(request.IsActive), "The desired active state must be supplied.");
			return ValidationProblem(ModelState);
		}

		var customer = await customerService.SetActiveAsync(id, request.IsActive.Value, CurrentUser(), ct);

		return customer is null
			? NotFound()
			: CustomerResponse.From(customer);
	}

	private async Task<CustomerResponse[]> SearchCustomersAsync(string? searchText, bool includeInactive, CancellationToken ct)
		=> (await customerService.SearchAsync(searchText, includeInactive, ct))
			.Select(CustomerResponse.From)
			.ToArray();

	private Task<Customer> CreateCustomerAsync(CustomerCreateRequest request, CancellationToken ct)
		=> customerService.CreateAsync(
			new CreateCustomerInput(request.DisplayCaption, request.Phone, request.Email, request.Notes),
			CurrentUser(),
			ct);

	private string CurrentUser()
		=> User.FindFirstValue(ClaimTypes.NameIdentifier)
			?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}

public sealed record CustomerCreateRequest(string DisplayCaption, string? Phone, string? Email, string? Notes);
public sealed record CustomerCreateFormModel(string ReturnTo);
public sealed record CustomerUpdateRequest(string DisplayCaption, string? Phone, string? Email, string? Notes);
public sealed record CustomerActivationRequest(bool? IsActive);
public sealed record CustomerSearchResponse(CustomerResponse[] Customers);
public sealed record CustomerDirectoryResponse(CustomerResponse[] Customers, string? SearchText, bool IncludeInactive);

public sealed record CustomerResponse(
	int Id,
	string DisplayCaption,
	string? Phone,
	string? Email,
	string? Notes,
	bool IsActive,
	string UpdatedBy,
	DateTimeOffset UpdatedAt)
{
	public static CustomerResponse From(Customer customer)
		=> new(customer.Id, customer.DisplayCaption, customer.Phone, customer.Email, customer.Notes, customer.IsActive, customer.UpdatedBy, customer.UpdatedAt);
}
