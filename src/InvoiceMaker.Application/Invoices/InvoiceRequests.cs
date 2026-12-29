using System.ComponentModel.DataAnnotations;

namespace InvoiceMaker.Application.Invoices;

public sealed record SaveInvoiceRequest(
    [Required, MaxLength(200)] string CompanyName,
    [MaxLength(500)] string? CompanyAddress,
    Guid CustomerId,
    DateOnly IssueDate,
    DateOnly? DueDate,
    [Range(0.0, 1.0)] decimal VatRate,
    [Required, MinLength(1)] IReadOnlyList<SaveInvoiceLineRequest> Lines) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate < IssueDate)
        {
            yield return new ValidationResult(
                "The due date can't be before the issue date.", [nameof(DueDate)]);
        }
    }
}

public sealed record SaveInvoiceLineRequest(
    [Required, MaxLength(500)] string Description,
    [Range(0.001, 1_000_000.0)] decimal Quantity,
    [Range(0.0, 1_000_000_000.0)] decimal UnitPrice);