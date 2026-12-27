using System.ComponentModel.DataAnnotations;

namespace OLAF.Web.Models.Customers;

public sealed class CustomerFormViewModel
{
	public int? CustomerId { get; set; }

	[Required(ErrorMessage = "A customer display caption is required.")]
	[StringLength(120)]
	public string DisplayCaption { get; set; } = string.Empty;

	public string? Phone { get; set; }
	public string? Email { get; set; }
	public string? Notes { get; set; }
	public string? FilterSearchText { get; set; }
	public bool FilterIncludeInactive { get; set; }
}