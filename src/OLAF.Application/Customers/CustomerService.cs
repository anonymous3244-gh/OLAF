using OLAF.Contracts.Application.Customers;
using OLAF.Contracts.Persistence.Customers;
using OLAF.Domain.Customers;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Application.Customers;

public sealed class CustomerService(ICustomerRepository repository, TimeProvider timeProvider) : ICustomerService
{
	public Task<Customer[]> SearchAsync(string? searchText, bool includeInactive, CancellationToken ct = default)
		=> repository.SearchAsync(searchText, includeInactive, ct);

	public Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default)
		=> repository.GetByIdAsync(id, ct);

	public Task<Customer> CreateAsync(string updatedBy, string displayCaption, string? phone = null, string? email = null, string? notes = null, CancellationToken ct = default)
		=> repository.AddAsync(new NewCustomer(displayCaption, phone, email, notes, updatedBy, timeProvider.GetUtcNow()), ct);

	public Task<Customer?> UpdateAsync(string updatedBy, int id, string displayCaption, string? phone = null, string? email = null, string? notes = null, CancellationToken ct = default)
		=> repository.UpdateAsync(id, new UpdatedCustomer(displayCaption, phone, email, notes, updatedBy, timeProvider.GetUtcNow()), ct);

	public Task<Customer?> SetActiveAsync(int id, bool isActive, string updatedBy, CancellationToken ct = default)
		=> repository.SetActiveAsync(id, isActive, updatedBy, timeProvider.GetUtcNow(), ct);
}
