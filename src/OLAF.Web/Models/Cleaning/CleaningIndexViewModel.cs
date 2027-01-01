using OLAF.Domain.Cleaning;
using System.Linq;

namespace OLAF.Web.Models.Cleaning;

public sealed class CleaningIndexViewModel
{
	public static CleaningIndexViewModel FromWorkflows(CleaningWorkflow[] workflows) => new()
	{
		Tasks = workflows
			.Where(w => !w.Reservation.IsCancelled)
			.Select(CleaningTaskCardViewModel.FromWorkflow)
			.ToArray()
	};

	public required CleaningTaskCardViewModel[] Tasks { get; init; }
}