namespace InvoiceMaker.Application.Abstractions;

public interface ICurrentUser
{
    Guid Id { get; }
}
