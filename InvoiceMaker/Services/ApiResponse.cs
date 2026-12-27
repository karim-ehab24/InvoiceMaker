using System.Net.Http.Headers;

namespace InvoiceMaker.Services;

internal static class ApiResponse
{
    public static void AddToken(this HttpRequestMessage request, UserSession session)
    {
        if (session.Current is { } current)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", current.Token);
        }
    }

    public static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;

        var isProblem = response.Content.Headers.ContentType?.MediaType
            == "application/problem+json";
        var problem = isProblem
            ? await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(
                cancellationToken)
            : null;

        var message = problem?.Errors.Values.SelectMany(errors => errors).FirstOrDefault()
            ?? problem?.Detail
            ?? problem?.Title
            ?? "The API couldn't complete the request.";

        throw new HttpRequestException(message, inner: null, response.StatusCode);
    }

    public static string Describe(HttpRequestException exception) =>
        exception.StatusCode is null
            ? "Couldn't reach the API. Check that it's running, then try again."
            : exception.Message;
}
