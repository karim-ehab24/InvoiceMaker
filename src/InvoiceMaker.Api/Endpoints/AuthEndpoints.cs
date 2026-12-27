using InvoiceMaker.Application.Auth;

using Microsoft.AspNetCore.Http.HttpResults;

namespace InvoiceMaker.Api.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth").AllowAnonymous();

        group.MapPost("/login", LoginAsync)
            .WithSummary("Sign in and get a token");
        group.MapPost("/register", RegisterAsync)
            .WithSummary("Create an account")
            .WithDescription("Send a guest token to keep that guest's customers and invoices.");
        group.MapPost("/guest", StartGuestSessionAsync)
            .WithSummary("Get a token for a temporary guest account");

        return app;
    }

    private static async Task<Results<Ok<AuthSession>, ProblemHttpResult>> LoginAsync(LoginRequest request, IAuthService service) =>
        ToResponse(await service.LoginAsync(request));

    private static async Task<Results<Ok<AuthSession>, ProblemHttpResult>> RegisterAsync(
        RegisterRequest request, IAuthService service) =>
        ToResponse(await service.RegisterAsync(request));

    private static async Task<Results<Ok<AuthSession>, ProblemHttpResult>>
        StartGuestSessionAsync(IAuthService service) =>
        ToResponse(await service.StartGuestSessionAsync());

    private static Results<Ok<AuthSession>, ProblemHttpResult> ToResponse(AuthResult result)
    {
        if (result.Session is not null) return TypedResults.Ok(result.Session);

        return result.Error switch
        {
            AuthError.InvalidCredentials => TypedResults.Problem(
                "The email or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized),
            AuthError.LockedOut => TypedResults.Problem(
                "Too many attempts. Try again in a few minutes.",
                statusCode: StatusCodes.Status429TooManyRequests),
            AuthError.EmailTaken => TypedResults.Problem(
                "An account with this email already exists.",
                statusCode: StatusCodes.Status409Conflict),
            _ => TypedResults.Problem(
                "The account couldn't be created.",
                statusCode: StatusCodes.Status400BadRequest)
        };
    }
}
