namespace InvoiceMaker.Application.Customers;

public sealed record CustomerDto(Guid Id, string Name, string? Address);
