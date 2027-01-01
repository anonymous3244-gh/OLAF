using System.Collections.Generic;

namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningProgressInput
{
	public int ReservationId { get; set; }
	public List<CleaningStepInput> Steps { get; set; } = new();
}