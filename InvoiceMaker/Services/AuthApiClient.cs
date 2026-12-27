using InvoiceMaker.Application.Auth;

namespace InvoiceMaker.Services;

public sealed class AuthApiClient(HttpClient http, UserSession session)
{
    public Task LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        StartSessionAsync("login", JsonContent.Create(request), cancellationToken);

    public Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default) =>
        StartSessionAsync("register", JsonContent.Create(request), cancellationToken);

    public Task ContinueAsGuestAsync(CancellationToken cancellationToken = default) =>
        StartSessionAsync("guest", content: null, cancellationToken);

    private async Task StartSessionAsync(string endpoint, HttpContent? content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/auth/{endpoint}")
        {
            Content = content
        };
        request.AddToken(session);

        using var response = await http.SendAsync(request, cancellationToken);
        await ApiResponse.EnsureSuccessAsync(response, cancellationToken);

        var started = await response.Content.ReadFromJsonAsync<AuthSession>(cancellationToken);
        await session.SignInAsync(started!);
    }
}
