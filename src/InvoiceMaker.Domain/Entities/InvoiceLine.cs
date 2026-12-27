namespace InvoiceMaker.Domain.Entities;

public sealed class InvoiceLine
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid InvoiceId { get; set; }
    public required string Description { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public int Position { get; set; }
    public decimal Amount =>
        Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
}