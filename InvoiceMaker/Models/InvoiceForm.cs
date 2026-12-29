using System.ComponentModel.DataAnnotations;
using InvoiceMaker.Application.Invoices;
using InvoiceMaker.Domain.Entities;

namespace InvoiceMaker.Models;

[ValidatableType]
public sealed class InvoiceForm : IValidatableObject
{
    [Required(ErrorMessage = "Enter your company name.")]
    [MaxLength(200, ErrorMessage = "Use 200 characters or fewer.")]
    public string? CompanyName { get; set; }

    [MaxLength(500, ErrorMessage = "Use 500 characters or fewer.")]
    public string? CompanyAddress { get; set; }

    [Required(ErrorMessage = "Choose a customer.")]
    public Guid? CustomerId { get; set; }

    [Required(ErrorMessage = "Enter an issue date.")]
    public DateOnly? IssueDate { get; set; }

    public DateOnly? DueDate { get; set; }

    [Range(0.0, 100.0, ErrorMessage = "Enter a VAT rate from 0 to 100.")]
    public decimal VatPercent { get; set; } = 14;

    [MinLength(1, ErrorMessage = "Add at least one line.")]
    public List<InvoiceLineForm> Lines { get; set; } = [];

    public static InvoiceForm From(InvoiceDto invoice) => new()
    {
        CompanyName = invoice.CompanyName,
        CompanyAddress = invoice.CompanyAddress,
        CustomerId = invoice.CustomerId,
        IssueDate = invoice.IssueDate,
        DueDate = invoice.DueDate,
        VatPercent = TrimZeros(invoice.VatRate * 100),
        Lines =
        [
            .. invoice.Lines.Select(line => new InvoiceLineForm
            {
                Description = line.Description,
                Quantity = TrimZeros(line.Quantity),
                UnitPrice = line.UnitPrice
            })
        ]
    };

    public SaveInvoiceRequest ToRequest() => new(
        CompanyName!,
        CompanyAddress,
        CustomerId!.Value,
        IssueDate!.Value,
        DueDate,
        VatPercent / 100,
        [
            .. Lines.Select(line => new SaveInvoiceLineRequest(
                line.Description!, line.Quantity!.Value, line.UnitPrice!.Value))
        ]);

    public Invoice ToPreview() => new()
    {
        OwnerId = Guid.Empty,
        Number = "",
        CompanyName = "",
        VatRate = VatPercent / 100,
        Lines =
        [
            .. Lines.Select(line => new InvoiceLine
            {
                Description = "",
                Quantity = line.Quantity ?? 0,
                UnitPrice = line.UnitPrice ?? 0
            })
        ]
    };

    private static decimal TrimZeros(decimal value) =>
        value / 1.0000000000000000000000000000m;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate < IssueDate)
        {
            yield return new ValidationResult(
                "The due date can't be before the issue date.", [nameof(DueDate)]);
        }
    }
}

public sealed class InvoiceLineForm
{
    [Required(ErrorMessage = "Enter a description.")]
    [MaxLength(500, ErrorMessage = "Use 500 characters or fewer.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Enter a quantity.")]
    [Range(0.001, 1_000_000.0, ErrorMessage = "Enter a quantity above 0.")]
    public decimal? Quantity { get; set; } = 1;

    [Required(ErrorMessage = "Enter a price.")]
    [Range(0.0, 1_000_000_000.0, ErrorMessage = "Enter a price of 0 or more.")]
    public decimal? UnitPrice { get; set; }
}
