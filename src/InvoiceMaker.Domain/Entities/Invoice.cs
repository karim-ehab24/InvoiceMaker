namespace InvoiceMaker.Domain.Entities;

public sealed class Invoice
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid OwnerId { get; init; }
    public required string Number { get; set; }

    public required string CompanyName { get; set; }
    public string? CompanyAddress { get; set; }

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateOnly IssueDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public decimal VatRate { get; set; }

    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;
    public DateOnly? PaidDate { get; private set; }

    public List<InvoiceLine> Lines { get; set; } = [];

    public decimal Subtotal => Lines.Sum(line => line.Amount);
    public decimal Vat => Math.Round(Subtotal * VatRate, 2, MidpointRounding.AwayFromZero);
    public decimal Total => Subtotal + Vat;

    public bool IsOverdue(DateOnly today) =>
        Status == InvoiceStatus.Sent && DueDate < today;

    public bool MarkSent()
    {
        if (Status != InvoiceStatus.Draft) return false;

        Status = InvoiceStatus.Sent;
        return true;
    }

    public bool MarkPaid(DateOnly paidDate)
    {
        if (Status != InvoiceStatus.Sent) return false;

        Status = InvoiceStatus.Paid;
        PaidDate = paidDate;
        return true;
    }
}