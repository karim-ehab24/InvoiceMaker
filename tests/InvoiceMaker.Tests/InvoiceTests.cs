using InvoiceMaker.Domain.Entities;

namespace InvoiceMaker.Tests;

public sealed class InvoiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 20);

    [Fact]
    public void Total_IncludesVat()
    {
        var invoice = CreateInvoice();

        Assert.Equal(4000m, invoice.Subtotal);
        Assert.Equal(560m, invoice.Vat);
        Assert.Equal(4560m, invoice.Total);
    }

    [Fact]
    public void MarkPaid_WhenDraft_IsRejected()
    {
        var invoice = CreateInvoice();

        Assert.False(invoice.MarkPaid(Today));
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Null(invoice.PaidDate);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void IsOverdue_OnlyAfterDueDate(int dueInDays, bool expected)
    {
        var invoice = CreateInvoice();
        invoice.DueDate = Today.AddDays(dueInDays);
        invoice.MarkSent();

        Assert.Equal(expected, invoice.IsOverdue(Today));
    }

    private static Invoice CreateInvoice() => new()
    {
        OwnerId = Guid.CreateVersion7(),
        Number = "INV-0001",
        CompanyName = "Nile Design Studio",
        VatRate = 0.14m,
        Lines =
        [
            new() { Description = "Menu design", Quantity = 1, UnitPrice = 3000 },
            new() { Description = "Printed menus", Quantity = 20, UnitPrice = 50 }
        ]
    };
}