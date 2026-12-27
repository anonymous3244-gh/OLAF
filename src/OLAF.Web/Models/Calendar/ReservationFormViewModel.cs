using System;
using System.ComponentModel.DataAnnotations;

namespace OLAF.Web.Models.Calendar;

public sealed class ReservationFormViewModel
{
	public int? ReservationId { get; set; }
	[Required] public string FacilityId { get; set; } = string.Empty;
	[Required] public string Type { get; set; } = "Customer";
	public int? CustomerId { get; set; }
	[Required] public DateTime Start { get; set; }
	[Required] public DateTime End { get; set; }
	public string? CustomerCaption { get; set; }
}