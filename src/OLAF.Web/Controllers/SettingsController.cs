using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OLAF.Contracts.Application.Cleaning;
using OLAF.Contracts.Application.Facilities;
using OLAF.Domain.Facilities;
using OLAF.Web.Authorization;
using OLAF.Web.Models.Settings;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.Manager)]
public sealed class SettingsController(IFacilityService facilities, ICleaningService cleaning, IWebHostEnvironment environment) : Controller
{
	[HttpGet] public IActionResult Index() => View();
	[HttpGet]
	public async Task<IActionResult> Units(bool includeInactive = false, CancellationToken ct = default)
		=> View(new UnitsViewModel { Units = includeInactive ? await facilities.GetAllAsync(ct) : await facilities.GetActiveAsync(ct), IncludeInactive = includeInactive });

	[HttpGet]
	public async Task<IActionResult> Edit(string? id, CancellationToken ct = default)
	{
		var unit = id is null ? null : await facilities.GetByIdIncludingInactiveAsync(id, ct);
		if (id is not null && unit is null) return NotFound();
		return View(new UnitEditViewModel { Id = unit?.Id, Name = unit?.Name ?? string.Empty, TagsText = unit is null ? string.Empty : string.Join(", ", unit.Tags), CleaningDurationHours = unit?.CleaningDuration.TotalHours ?? 1, IsActive = unit?.IsActive ?? true, Checklist = unit?.Checklist.Select(x => new UnitChecklistItemInput { Id = x.Id, Title = x.Title, ReferencePhoto = x.ReferencePhoto }).ToList() ?? new() });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Save(UnitEditViewModel model, CancellationToken ct = default)
	{
		if (model.CleaningDurationHours <= 0 || model.CleaningDurationHours > 24) ModelState.AddModelError(nameof(model.CleaningDurationHours), "Enter a duration greater than zero and no more than 24 hours.");
		if (string.IsNullOrWhiteSpace(model.Name)) ModelState.AddModelError(nameof(model.Name), "A unit name is required.");
		var steps = model.Checklist.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select((x, i) => new FacilityChecklistItem(string.IsNullOrWhiteSpace(x.Id) ? Guid.NewGuid().ToString("N") : x.Id, x.Title.Trim(), x.ReferencePhoto ?? string.Empty, i + 1)).ToArray();
		if (steps.Length == 0 || steps.Any(x => string.IsNullOrWhiteSpace(x.ReferencePhoto))) ModelState.AddModelError(nameof(model.Checklist), "Add at least one checklist step, and give every step a title and reference photo.");
		if (!ModelState.IsValid) return View("Edit", model);
		var tags = (model.TagsText ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		var isNew = string.IsNullOrWhiteSpace(model.Id);
		if (isNew)
		{
			var created = await facilities.CreateAsync(model.Name, tags, TimeSpan.FromHours(model.CleaningDurationHours), steps, ct);
			model.Id = created.Id;
		}
		else
		{
			await cleaning.PrepareFacilityChecklistChangeAsync(model.Id!, ct);
			if (!await facilities.UpdateAsync(model.Id!, model.Name, tags, TimeSpan.FromHours(model.CleaningDurationHours), ct)) return NotFound();
		}
		if (!isNew && !await facilities.UpdateChecklistAsync(model.Id!, steps, ct)) return NotFound();
		await facilities.SetActiveAsync(model.Id!, model.IsActive, ct);
		return RedirectToAction(nameof(Edit), new { id = model.Id });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> UploadReferencePhoto(IFormFile? photo, CancellationToken ct = default)
	{
		if (photo is null || photo.Length == 0) return BadRequest("Choose an image.");
		if (photo.Length > 5 * 1024 * 1024) return BadRequest("Images must be 5 MB or smaller.");
		await using var input = new MemoryStream();
		await photo.CopyToAsync(input, ct);
		var bytes = input.ToArray();
		var type = GetImageContentType(bytes);
		if (type is null) return BadRequest("Use a valid JPEG, PNG or WebP image.");
		var extension = type == "image/jpeg" ? ".jpg" : type == "image/png" ? ".png" : ".webp";
		var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
		var directory = Path.Combine(webRoot, "uploads", "cleaning");
		Directory.CreateDirectory(directory);
		var fileName = Guid.NewGuid().ToString("N") + extension;
		await System.IO.File.WriteAllBytesAsync(Path.Combine(directory, fileName), bytes, ct);
		return Content("/uploads/cleaning/" + fileName, "text/plain");
	}

	private static string? GetImageContentType(byte[] bytes)
	{
		if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) return "image/jpeg";
		if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A) return "image/png";
		if (bytes.Length >= 12 && System.Text.Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP") return "image/webp";
		return null;
	}
}
