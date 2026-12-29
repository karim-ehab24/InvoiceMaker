using InvoiceMaker.Domain.Entities;

namespace InvoiceMaker.Application.Invoices;

public sealed record InvoiceSummaryDto(
    Guid Id,
    string Number,
    string CustomerName,
    DateOnly? DueDate,
    InvoiceStatus Status,
    bool IsOverdue,
    decimal Total)
{
    public static InvoiceSummaryDto From(Invoice invoice, DateOnly today) => new(
        invoice.Id, invoice.Number, invoice.Customer!.Name, invoice.DueDate,
        invoice.Status, invoice.IsOverdue(today), invoice.Total);
}

public sealed record InvoiceLineDto(
    string Description, 
    decimal Quantity, 
    decimal UnitPrice, 
    decimal Amount);

public sealed record InvoiceDto(
    Guid Id, string Number, string CompanyName, string? CompanyAddress,
    Guid CustomerId, string CustomerName,
    string? CustomerAddress, DateOnly IssueDate, DateOnly? DueDate,
    DateOnly? PaidDate, InvoiceStatus Status, bool IsOverdue, decimal VatRate,
    decimal Subtotal, decimal Vat, decimal Total,
    IReadOnlyList<InvoiceLineDto> Lines)
{
    public static InvoiceDto From(Invoice invoice, DateOnly today) => new(
        invoice.Id, invoice.Number, invoice.CompanyName, invoice.CompanyAddress,
        invoice.CustomerId, invoice.Customer!.Name,
        invoice.Customer.Address, invoice.IssueDate, invoice.DueDate,
        invoice.PaidDate, invoice.Status, invoice.IsOverdue(today), invoice.VatRate,
        invoice.Subtotal, invoice.Vat, invoice.Total,
        [.. invoice.Lines
            .OrderBy(l => l.Position)
            .Select(l => new InvoiceLineDto(
                l.Description, l.Quantity, l.UnitPrice, l.Amount))]);
}