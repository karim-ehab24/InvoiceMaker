using InvoiceMaker.Application.Abstractions;
using InvoiceMaker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMaker.Application.Customers;

public sealed class CustomerService(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(
        CancellationToken cancellationToken) =>
        await db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerDto(c.Id, c.Name, c.Address))
            .ToListAsync(cancellationToken);

    public async Task<CustomerDto> CreateAsync(
        SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            OwnerId = currentUser.Id,
            Name = request.Name.Trim(),
            Address = CleanAddress(request)
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return new CustomerDto(customer.Id, customer.Name, customer.Address);
    }

    public async Task<CustomerResult> UpdateAsync(
        Guid id, SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (customer is null) return CustomerResult.CustomerNotFound;

        customer.Name = request.Name.Trim();
        customer.Address = CleanAddress(request);

        await db.SaveChangesAsync(cancellationToken);
        return CustomerResult.Ok;
    }

    public async Task<CustomerResult> DeleteAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (customer is null) return CustomerResult.CustomerNotFound;
        if (await db.Invoices.AnyAsync(i => i.CustomerId == id, cancellationToken))
        {
            return CustomerResult.HasInvoices;
        }

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(cancellationToken);
        return CustomerResult.Ok;
    }

    private static string? CleanAddress(SaveCustomerRequest request) =>
        string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
}
