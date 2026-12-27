namespace InvoiceMaker.Application.Invoices;

public enum InvoiceResult
{
    Ok,
    InvoiceNotFound,
    CustomerNotFound,
    InvalidStatus
}