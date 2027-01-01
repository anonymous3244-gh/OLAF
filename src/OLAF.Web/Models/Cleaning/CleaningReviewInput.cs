using System.Collections.Generic;

namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningReviewInput
{
	public bool Approved { get; set; }
	public Dictionary<string, string> Comments { get; set; } = new();
}