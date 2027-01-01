using System;

namespace OLAF.Domain.Customers;

public sealed class Customer
{
	public Customer(int id, string displayCaption, string? phone, string? email, string? notes, string updatedBy, DateTimeOffset updatedAt, bool isActive = true)
	{
		if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
		Id = id;
		DisplayCaption = RequireCaption(displayCaption);
		Phone = phone;
		Email = email;
		Notes = notes;
		UpdatedBy = RequireUpdatedBy(updatedBy);
		UpdatedAt = updatedAt;
		IsActive = isActive;
	}

	public int Id { get; }
	public string DisplayCaption { get; private set; }
	public string? Phone { get; private set; }
	public string? Email { get; private set; }
	public string? Notes { get; private set; }
	public string UpdatedBy { get; private set; }
	public DateTimeOffset UpdatedAt { get; private set; }
	public bool IsActive { get; private set; }

	public Customer Update(string displayCaption, string? phone, string? email, string? notes, string updatedBy, DateTimeOffset updatedAt)
	{
		if (IsNotChanged(displayCaption, phone, email, notes)) return this;
		displayCaption = RequireCaption(displayCaption);
		updatedBy = RequireUpdatedBy(updatedBy);
		DisplayCaption = displayCaption;
		Phone = phone;
		Email = email;
		Notes = notes;
		UpdatedBy = updatedBy;
		UpdatedAt = updatedAt;
		return this;
	}

	private bool IsNotChanged(string displayCaption, string? phone, string? email, string? notes)
		=> DisplayCaption == displayCaption && Phone == phone && Email == email && Notes == notes;

	public Customer SetActive(bool isActive, string updatedBy, DateTimeOffset updatedAt)
	{
		if (IsActive == isActive) return this;
		updatedBy = RequireUpdatedBy(updatedBy);
		IsActive = isActive;
		UpdatedBy = updatedBy;
		UpdatedAt = updatedAt;
		return this;
	}

	private static string RequireCaption(string value)
		=> string.IsNullOrWhiteSpace(value)
			? throw new ArgumentException("A customer display caption is required.", nameof(value))
			: value;

	private static string RequireUpdatedBy(string value)
		=> string.IsNullOrWhiteSpace(value)
			? throw new ArgumentException("The user performing the change is required.", nameof(value))
			: value;
}
