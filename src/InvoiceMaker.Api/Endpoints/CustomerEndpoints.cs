using InvoiceMaker.Application.Customers;

using Microsoft.AspNetCore.Http.HttpResults;

namespace InvoiceMaker.Api.Endpoints;

internal static class CustomerEndpoints
{
    private const string BaseRoute = "/api/customers";

    public static IEndpointRouteBuilder MapCustomerEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(BaseRoute).WithTags("Customers").RequireAuthorization();

        group.MapGet("/", GetAllAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return app;
    }

    private static async Task<Ok<IReadOnlyList<CustomerDto>>> GetAllAsync(CustomerService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.GetAllAsync(cancellationToken));

    private static async Task<Created<CustomerDto>> CreateAsync(SaveCustomerRequest request, CustomerService service,
        CancellationToken cancellationToken) =>
        TypedResults.Created(
            BaseRoute, await service.CreateAsync(request, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> UpdateAsync(
        Guid id, SaveCustomerRequest request, CustomerService service,
        CancellationToken cancellationToken) =>
        ToResponse(await service.UpdateAsync(id, request, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, CustomerService service, CancellationToken cancellationToken) =>
        ToResponse(await service.DeleteAsync(id, cancellationToken));

    private static Results<NoContent, ProblemHttpResult> ToResponse(CustomerResult result) => result switch
        {
            CustomerResult.Ok => TypedResults.NoContent(),
            CustomerResult.CustomerNotFound => TypedResults.Problem(
                "Customer not found.", statusCode: StatusCodes.Status404NotFound),
            CustomerResult.HasInvoices => TypedResults.Problem(
                "This customer has invoices, so they can't be deleted.",
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
        };
}
