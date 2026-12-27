using System.ComponentModel.DataAnnotations;
using InvoiceMaker.Application.Customers;

namespace InvoiceMaker.Models;

public sealed class CustomerForm
{
    [Required(ErrorMessage = "Enter a name.")]
    [MaxLength(200, ErrorMessage = "Use 200 characters or fewer.")]
    public string? Name { get; set; }

    [MaxLength(500, ErrorMessage = "Use 500 characters or fewer.")]
    public string? Address { get; set; }

    public static CustomerForm From(CustomerDto customer) =>
        new() { Name = customer.Name, Address = customer.Address };

    public SaveCustomerRequest ToRequest() => new(Name!, Address);
}
