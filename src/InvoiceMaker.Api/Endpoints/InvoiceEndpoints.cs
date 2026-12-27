using InvoiceMaker.Application.Invoices;
using InvoiceMaker.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;

namespace InvoiceMaker.Api.Endpoints;

internal static class InvoiceEndpoints
{
    private const string GetInvoiceRoute = "GetInvoice";

    public static IEndpointRouteBuilder MapInvoiceEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/invoices").WithTags("Invoices").RequireAuthorization();

        group.MapGet("/", GetAllAsync);
        group.MapGet("/{id:guid}", GetAsync).WithName(GetInvoiceRoute);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);
        group.MapPost("/{id:guid}/send", SendAsync);
        group.MapPost("/{id:guid}/pay", PayAsync);

        return app;
    }

    private static async Task<Ok<IReadOnlyList<InvoiceSummaryDto>>> GetAllAsync(InvoiceStatus? status, InvoiceService service,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.GetAllAsync(status, cancellationToken));

    private static async Task<Results<Ok<InvoiceDto>, ProblemHttpResult>> GetAsync(
        Guid id, InvoiceService service, CancellationToken cancellationToken)
    {
        var invoice = await service.GetAsync(id, cancellationToken);
        if (invoice is null) return ToProblem(InvoiceResult.InvoiceNotFound);

        return TypedResults.Ok(invoice);
    }

    private static async Task<Results<CreatedAtRoute<InvoiceDto>, ProblemHttpResult>>
        CreateAsync(SaveInvoiceRequest request, InvoiceService service,
            CancellationToken cancellationToken)
    {
        var id = await service.CreateAsync(request, cancellationToken);
        if (id is null) return ToProblem(InvoiceResult.CustomerNotFound);

        var invoice = await service.GetAsync(id.Value, cancellationToken);
        return TypedResults.CreatedAtRoute(invoice, GetInvoiceRoute, new { id });
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> UpdateAsync(
        Guid id, SaveInvoiceRequest request, InvoiceService service,
        CancellationToken cancellationToken) =>
        ToResponse(await service.UpdateAsync(id, request, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, InvoiceService service, CancellationToken cancellationToken) =>
        ToResponse(await service.DeleteDraftAsync(id, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> SendAsync(
        Guid id, InvoiceService service, CancellationToken cancellationToken) =>
        ToResponse(await service.MarkSentAsync(id, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> PayAsync(Guid id, InvoiceService service,
     CancellationToken cancellationToken) =>
        ToResponse(await service.MarkPaidAsync(id, cancellationToken));

    private static Results<NoContent, ProblemHttpResult> ToResponse(
        InvoiceResult result)
    {
        if (result == InvoiceResult.Ok) return TypedResults.NoContent();

        return ToProblem(result);
    }

    private static ProblemHttpResult ToProblem(InvoiceResult result) => result switch
    {
        InvoiceResult.InvoiceNotFound => TypedResults.Problem(
            "Invoice not found.", statusCode: StatusCodes.Status404NotFound),
        InvoiceResult.CustomerNotFound => TypedResults.Problem(
            "Customer not found.", statusCode: StatusCodes.Status400BadRequest),
        InvoiceResult.InvalidStatus => TypedResults.Problem(
            "The invoice's status doesn't allow this.",
            statusCode: StatusCodes.Status409Conflict),
        _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
    };
}