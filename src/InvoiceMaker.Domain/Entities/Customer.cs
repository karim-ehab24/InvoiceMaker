namespace InvoiceMaker.Domain.Entities;

public sealed class Customer
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid OwnerId { get; init; }
    public required string Name { get; set; }
    public string? Address { get; set; }
}