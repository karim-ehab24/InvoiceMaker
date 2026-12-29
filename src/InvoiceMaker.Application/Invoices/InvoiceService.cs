using System.Globalization;
using InvoiceMaker.Application.Abstractions;
using InvoiceMaker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMaker.Application.Invoices;

public sealed class InvoiceService(
    IAppDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
{
    private const string NumberPrefix = "INV-";

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    public async Task<IReadOnlyList<InvoiceSummaryDto>> GetAllAsync(InvoiceStatus? status, CancellationToken cancellationToken)
    {
        var query = db.Invoices.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(i => i.Status == status);
        }

        var invoices = await query
            .Include(i => i.Customer)
            .Include(i => i.Lines)
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.Number)
            .ToListAsync(cancellationToken);

        var today = Today;
        return [.. invoices.Select(i => InvoiceSummaryDto.From(i, today))];
    }

    public async Task<InvoiceDto?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        return invoice is null ? null : InvoiceDto.From(invoice, Today);
    }

    public async Task<Guid?> CreateAsync(SaveInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (!await CustomerExistsAsync(request.CustomerId, cancellationToken))
        {
            return null;
        }

        var invoice = new Invoice
        {
            OwnerId = currentUser.Id,
            Number = await NextNumberAsync(cancellationToken),
            CompanyName = request.CompanyName,
            CompanyAddress = request.CompanyAddress,
            CustomerId = request.CustomerId,
            IssueDate = request.IssueDate,
            DueDate = request.DueDate,
            VatRate = request.VatRate,
            Lines = ToLines(request)
        };

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(cancellationToken);
        return invoice.Id;
    }

    public async Task<InvoiceResult> UpdateAsync(Guid id, SaveInvoiceRequest request, CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (invoice is null) return InvoiceResult.InvoiceNotFound;
        if (invoice.Status != InvoiceStatus.Draft) return InvoiceResult.InvalidStatus;
        if (!await CustomerExistsAsync(request.CustomerId, cancellationToken))
        {
            return InvoiceResult.CustomerNotFound;
        }

        invoice.CompanyName = request.CompanyName;
        invoice.CompanyAddress = request.CompanyAddress;
        invoice.CustomerId = request.CustomerId;
        invoice.IssueDate = request.IssueDate;
        invoice.DueDate = request.DueDate;
        invoice.VatRate = request.VatRate;
        invoice.Lines.Clear();
        invoice.Lines.AddRange(ToLines(request));

        await db.SaveChangesAsync(cancellationToken);
        return InvoiceResult.Ok;
    }

    public Task<InvoiceResult> MarkSentAsync(Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, invoice => invoice.MarkSent(), cancellationToken);

    public Task<InvoiceResult> MarkPaidAsync(Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, invoice => invoice.MarkPaid(Today), cancellationToken);

    public async Task<InvoiceResult> DeleteDraftAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (invoice is null) return InvoiceResult.InvoiceNotFound;
        if (invoice.Status != InvoiceStatus.Draft) return InvoiceResult.InvalidStatus;

        db.Invoices.Remove(invoice);
        await db.SaveChangesAsync(cancellationToken);
        return InvoiceResult.Ok;
    }

    private async Task<InvoiceResult> ChangeStatusAsync(Guid id, Func<Invoice, bool> change, CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (invoice is null) return InvoiceResult.InvoiceNotFound;
        if (!change(invoice)) return InvoiceResult.InvalidStatus;

        await db.SaveChangesAsync(cancellationToken);
        return InvoiceResult.Ok;
    }

    private Task<bool> CustomerExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Customers.AnyAsync(c => c.Id == id, cancellationToken);

    private async Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var last = await db.Invoices
            .OrderByDescending(i => i.Number.Length)
            .ThenByDescending(i => i.Number)
            .Select(i => i.Number)
            .FirstOrDefaultAsync(cancellationToken);

        var next = last is null
            ? 1
            : int.Parse(last[NumberPrefix.Length..], CultureInfo.InvariantCulture) + 1;

        return $"{NumberPrefix}{next:D4}";
    }

    private static List<InvoiceLine> ToLines(SaveInvoiceRequest request) =>
        [.. request.Lines.Select((line, index) => new InvoiceLine
        {
            Position = index,
            Description = line.Description,
            Quantity = line.Quantity,
            UnitPrice = line.UnitPrice
        })];
}