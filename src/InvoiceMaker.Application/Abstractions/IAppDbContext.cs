using InvoiceMaker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMaker.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Customer> Customers { get; }
    DbSet<Invoice> Invoices { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}