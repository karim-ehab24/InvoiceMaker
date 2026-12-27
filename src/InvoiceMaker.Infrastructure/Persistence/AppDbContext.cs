using InvoiceMaker.Application.Abstractions;
using InvoiceMaker.Domain.Entities;
using InvoiceMaker.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMaker.Infrastructure.Persistence;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : IdentityUserContext<AppUser, Guid>(options), IAppDbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    private Guid CurrentUserId => currentUser.Id;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        builder.Entity<Customer>().HasQueryFilter(c => c.OwnerId == CurrentUserId);
        builder.Entity<Invoice>().HasQueryFilter(i => i.OwnerId == CurrentUserId);
    }
}
