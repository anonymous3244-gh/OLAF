using OLAF.Domain.Customers;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Application.Customers;

public interface ICustomerService
{
	Task<Customer[]> SearchAsync(string? searchText, bool includeInactive, CancellationToken ct = default);
	Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default);
	Task<Customer> CreateAsync(CreateCustomerInput input, string updatedBy, CancellationToken ct = default);
	Task<Customer?> UpdateAsync(int id, UpdateCustomerInput input, string updatedBy, CancellationToken ct = default);
	Task<Customer?> SetActiveAsync(int id, bool isActive, string updatedBy, CancellationToken ct = default);
}

public sealed record CreateCustomerInput(string DisplayCaption, string? Phone, string? Email, string? Notes);
public sealed record UpdateCustomerInput(string DisplayCaption, string? Phone, string? Email, string? Notes);
