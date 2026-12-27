using OLAF.Domain.Customers;
using System.Threading;
using System.Threading.Tasks;

namespace OLAF.Contracts.Application.Customers;

public interface ICustomerService
{
	Task<Customer[]> SearchAsync(string? searchText, bool includeInactive, CancellationToken ct = default);
	Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default);
	Task<Customer> CreateAsync(string updatedBy, string displayCaption, string? phone = null, string? email = null, string? notes = null, CancellationToken ct = default);
	Task<Customer?> UpdateAsync(string updatedBy, int id, string displayCaption, string? phone = null, string? email = null, string? notes = null, CancellationToken ct = default);
	Task<Customer?> SetActiveAsync(int id, bool isActive, string updatedBy, CancellationToken ct = default);
}
