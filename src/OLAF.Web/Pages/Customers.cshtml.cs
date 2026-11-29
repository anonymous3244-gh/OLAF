using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OLAF.Contracts.Application.Customers;
using OLAF.Contracts.Authorization;
using OLAF.Domain.Customers;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OLAF.Web.Pages;

[Authorize(Policy = AuthorizationPolicies.Manager)]
public sealed class CustomersModel(ICustomerService customers) : PageModel
{
	public IReadOnlyList<Customer> Customers { get; private set; } = [];

	public async Task OnGetAsync()
	{
		Customers = await customers.SearchAsync(null, false, HttpContext.RequestAborted);
	}
}
