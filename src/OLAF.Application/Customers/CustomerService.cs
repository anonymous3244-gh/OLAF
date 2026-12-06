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

	public Task<Customer> CreateAsync(CreateCustomerInput input, string updatedBy, CancellationToken ct = default)
	{
		ArgumentNullException.ThrowIfNull(input);
		return repository.AddAsync(new NewCustomer(input.DisplayCaption, input.Phone, input.Email, input.Notes, updatedBy, timeProvider.GetUtcNow()), ct);
	}

	public Task<Customer?> UpdateAsync(int id, UpdateCustomerInput input, string updatedBy, CancellationToken ct = default)
	{
		ArgumentNullException.ThrowIfNull(input);
		return repository.UpdateAsync(id, new UpdatedCustomer(input.DisplayCaption, input.Phone, input.Email, input.Notes, updatedBy, timeProvider.GetUtcNow()), ct);
	}

	public Task<Customer?> SetActiveAsync(int id, bool isActive, string updatedBy, CancellationToken ct = default)
		=> repository.SetActiveAsync(id, isActive, updatedBy, timeProvider.GetUtcNow(), ct);
}
