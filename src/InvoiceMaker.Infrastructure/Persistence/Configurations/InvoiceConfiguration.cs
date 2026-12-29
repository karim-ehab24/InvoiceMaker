using InvoiceMaker.Domain.Entities;
using InvoiceMaker.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceMaker.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.Number).HasMaxLength(20);
        builder.HasIndex(i => new { i.OwnerId, i.Number }).IsUnique();

        builder.Property(i => i.CompanyName).HasMaxLength(200);
        builder.Property(i => i.CompanyAddress).HasMaxLength(500);
        builder.Property(i => i.VatRate).HasPrecision(5, 4);
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(i => i.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Customer)
            .WithMany()
            .HasForeignKey(i => i.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Lines)
            .WithOne()
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}