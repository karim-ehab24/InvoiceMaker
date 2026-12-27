using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using InvoiceMaker.Application.Customers;
using InvoiceMaker.Application.Invoices;

namespace InvoiceMaker.Services;

public sealed class InvoiceApiClient(HttpClient http, UserSession session)
{
    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<CustomerDto>>("api/customers", cancellationToken) ?? [];

    public Task CreateCustomerAsync(
        SaveCustomerRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/customers", request, cancellationToken);

    public Task UpdateCustomerAsync(
        Guid id, SaveCustomerRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, $"api/customers/{id}", request, cancellationToken);

    public Task DeleteCustomerAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/customers/{id}", body: null, cancellationToken);

    public async Task<IReadOnlyList<InvoiceSummaryDto>> GetInvoicesAsync(
        CancellationToken cancellationToken = default) =>
        await GetAsync<List<InvoiceSummaryDto>>("api/invoices", cancellationToken) ?? [];

    public Task<InvoiceDto?> GetInvoiceAsync(
        Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<InvoiceDto>($"api/invoices/{id}", cancellationToken);

    public async Task<Guid> CreateAsync(
        SaveInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await SendCoreAsync(
            HttpMethod.Post, "api/invoices", request, cancellationToken);
        await ApiResponse.EnsureSuccessAsync(response, cancellationToken);

        var invoice = await response.Content.ReadFromJsonAsync<InvoiceDto>(
            Json, cancellationToken);
        return invoice!.Id;
    }

    public Task UpdateAsync(
        Guid id, SaveInvoiceRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, $"api/invoices/{id}", request, cancellationToken);

    public Task MarkSentAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/invoices/{id}/send", body: null, cancellationToken);

    public Task MarkPaidAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/invoices/{id}/pay", body: null, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/invoices/{id}", body: null, cancellationToken);

    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
        where T : class
    {
        using var response = await SendCoreAsync(HttpMethod.Get, url, body: null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;

        await ApiResponse.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
    }

    private async Task SendAsync(
        HttpMethod method, string url, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, url, body, cancellationToken);
        await ApiResponse.EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string url, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);
        request.AddToken(session);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        }

        var response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await session.SignOutAsync("Your session has ended. Sign in again to continue.");
        }

        return response;
    }
}
