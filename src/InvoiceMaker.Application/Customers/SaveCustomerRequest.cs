using System.ComponentModel.DataAnnotations;

namespace InvoiceMaker.Application.Customers;

public sealed record SaveCustomerRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(500)] string? Address);
