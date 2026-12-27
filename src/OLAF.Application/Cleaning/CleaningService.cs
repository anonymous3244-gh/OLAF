using OLAF.Contracts.Application.Cleaning;
using OLAF.Contracts.Application.Reservations;
using OLAF.Contracts.Persistence.Cleaning;
using OLAF.Domain.Cleaning;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Cleaning;

public sealed class CleaningService(ICleaningRepository cleaning, IReservationService reservations, TimeProvider timeProvider) : ICleaningService
{
	private static readonly CleaningChecklistTemplateItem[] SampleChecklist =
	{
		new("entry", "Entry and floors", "Photograph the entrance from the doorway, including the floor and the area immediately inside.", "images/cleaning/entry.svg", 1),
		new("kitchen", "Kitchen and sink", "Stand in front of the counter. Include the sink, faucet, worktop and the front of the cabinets.", "images/cleaning/kitchen.svg", 2),
		new("bathroom", "Bathroom and shower", "Photograph the shower from the bathroom doorway. Keep the shower floor, glass and fixtures in frame.", "images/cleaning/bathroom.svg", 3),
		new("bedroom", "Bedroom and bed", "Photograph the bed from its foot, showing the complete bed and both bedside areas.", "images/cleaning/bedroom.svg", 4),
		new("living", "Living area", "Photograph the seating area from the room entrance, including the floor and visible surfaces.", "images/cleaning/living.svg", 5)
	};

	public async Task<CleaningWorkflow[]> GetStaffTasksAsync(string staffId, CancellationToken ct = default)
	{
		await EnsureWorkflowsAsync(ct);
		return await cleaning.GetStaffTasksAsync(staffId, ct);
	}

	public async Task<CleaningWorkflow?> GetByReservationIdAsync(int reservationId, CancellationToken ct = default)
	{
		var reservation = await reservations.GetByIdAsync(reservationId, ct);
		if (reservation is null || reservation.Type != OLAF.Domain.Reservations.ReservationType.Cleaning || reservation.IsCancelled) return null;
		return await cleaning.GetOrCreateAsync(reservation, SampleChecklist, ct);
	}

	public async Task<CleaningWorkflow[]> GetReviewQueueAsync(CancellationToken ct = default)
	{
		await EnsureWorkflowsAsync(ct);
		return await cleaning.GetReviewQueueAsync(ct);
	}

	public Task<bool> ClaimAsync(int reservationId, string staffId, CancellationToken ct = default)
		=> cleaning.ClaimAsync(reservationId, staffId, ct);

	public Task<bool> SaveProgressAsync(int reservationId, string staffId, IReadOnlyList<CleaningStepUpdate> updates, CancellationToken ct = default)
		=> cleaning.SaveProgressAsync(reservationId, staffId, updates, ct);

	public Task<bool> SubmitAsync(int reservationId, string staffId, CancellationToken ct = default)
		=> cleaning.SubmitAsync(reservationId, staffId, ct);

	public Task<bool> ReviewAsync(int reservationId, string reviewerId, bool approved, IReadOnlyDictionary<string, string> comments, CancellationToken ct = default)
		=> cleaning.ReviewAsync(reservationId, reviewerId, approved, comments, timeProvider.GetUtcNow(), ct);

	private async Task EnsureWorkflowsAsync(CancellationToken ct)
	{
		var reservationsToClean = await reservations.GetCleaningReservationsAsync(ct);
		foreach (var reservation in reservationsToClean)
			await cleaning.GetOrCreateAsync(reservation, SampleChecklist, ct);
	}
}