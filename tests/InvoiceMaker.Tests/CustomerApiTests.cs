using System.Net;
using System.Net.Http.Json;
using InvoiceMaker.Application.Customers;
using InvoiceMaker.Application.Invoices;

namespace InvoiceMaker.Tests;

[Collection(ApiCollection.Name)]
public sealed class CustomerApiTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/customers";

    private HttpClient _client = null!;

    public async Task InitializeAsync() => _client = await factory.CreateGuestClientAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetAll_IsSortedByName()
    {
        await CreateCustomerAsync("Nile Cafe", null);
        await CreateCustomerAsync("Delta Print", null);

        Assert.Equal(["Delta Print", "Nile Cafe"], (await GetAllAsync()).Select(c => c.Name));
    }

    [Fact]
    public async Task Create_TrimsAndSavesCustomer()
    {
        var customer = await CreateCustomerAsync("  Cairo Dental ", " ");

        Assert.Contains(new CustomerDto(customer.Id, "Cairo Dental", null), await GetAllAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithoutName_ReturnsBadRequest(string name)
    {
        var response = await _client.PostAsJsonAsync(Url, new SaveCustomerRequest(name, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ChangesCustomer()
    {
        var customer = await CreateCustomerAsync("Old name", null);

        var response = await _client.PutAsJsonAsync(
            $"{Url}/{customer.Id}", new SaveCustomerRequest("New name", "Giza"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(new CustomerDto(customer.Id, "New name", "Giza"), await GetAllAsync());
    }

    [Fact]
    public async Task Update_WhenMissing_ReturnsNotFound()
    {
        var response = await _client.PutAsJsonAsync(
            $"{Url}/{Guid.NewGuid()}", new SaveCustomerRequest("Nobody", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WithoutInvoices_RemovesCustomer()
    {
        var customer = await CreateCustomerAsync("Short stay", null);

        var response = await _client.DeleteAsync($"{Url}/{customer.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(await GetAllAsync(), c => c.Id == customer.Id);
    }

    [Fact]
    public async Task Delete_WithInvoices_ReturnsConflict()
    {
        var customer = await CreateCustomerAsync("Has an invoice", null);
        var created = await _client.PostAsJsonAsync("/api/invoices", new SaveInvoiceRequest(
            "Nile Design Studio", null, customer.Id, new DateOnly(2026, 12, 20), null, 0.14m, [new("Logo", 1, 100)]));
        created.EnsureSuccessStatusCode();

        var response = await _client.DeleteAsync($"{Url}/{customer.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task<List<CustomerDto>> GetAllAsync() =>
        (await _client.GetFromJsonAsync<List<CustomerDto>>(Url))!;

    private async Task<CustomerDto> CreateCustomerAsync(string name, string? address)
    {
        var response = await _client.PostAsJsonAsync(
            Url, new SaveCustomerRequest(name, address));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CustomerDto>())!;
    }
}
