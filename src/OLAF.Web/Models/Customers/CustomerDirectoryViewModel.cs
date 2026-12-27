using OLAF.Domain.Customers;

namespace OLAF.Web.Models.Customers;

public sealed class CustomerDirectoryViewModel
{
	public string? SearchText { get; set; }
	public bool IncludeInactive { get; set; }
	public Customer[] Results { get; set; } = [];
}