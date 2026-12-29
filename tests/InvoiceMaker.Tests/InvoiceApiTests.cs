using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using InvoiceMaker.Application.Customers;
using InvoiceMaker.Application.Invoices;
using InvoiceMaker.Domain.Entities;

namespace InvoiceMaker.Tests;

[Collection(ApiCollection.Name)]
public sealed class InvoiceApiTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/invoices";

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private SaveInvoiceRequest _validRequest = new(
        CompanyName: "Nile Design Studio",
        CompanyAddress: "Cairo, Egypt",
        CustomerId: Guid.Empty,
        IssueDate: new DateOnly(2026, 12, 20),
        DueDate: new DateOnly(2026, 12, 30),
        VatRate: 0.14m,
        Lines:
        [
            new("Menu design", 1, 3000),
            new("Printed menus", 20, 50)
        ]);

    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _client = await factory.CreateGuestClientAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/customers", new SaveCustomerRequest("Nile Cafe", "Dokki, Giza"));
        var customer = await response.Content.ReadFromJsonAsync<CustomerDto>();
        _validRequest = _validRequest with { CustomerId = customer!.Id };
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Create_ReturnsDraftWithTotal()
    {
        var invoice = await CreateInvoiceAsync();

        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Equal(4560m, invoice.Total);
        Assert.Equal("INV-0001", invoice.Number);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task Create_WithoutCompanyName_ReturnsBadRequest(string? companyName)
    {
        var response = await _client.PostAsJsonAsync(
            Url, _validRequest with { CompanyName = companyName! });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ChangesCompanyOnThatInvoiceOnly()
    {
        var first = await CreateInvoiceAsync();
        var second = await CreateInvoiceAsync();

        await _client.PutAsJsonAsync($"{Url}/{second.Id}",
            _validRequest with { CompanyName = "Delta Studio", CompanyAddress = null });
        first = await _client.GetFromJsonAsync<InvoiceDto>($"{Url}/{first.Id}", Json);
        second = await _client.GetFromJsonAsync<InvoiceDto>($"{Url}/{second.Id}", Json);

        Assert.Equal("Nile Design Studio", first!.CompanyName);
        Assert.Equal("Cairo, Egypt", first.CompanyAddress);
        Assert.Equal("Delta Studio", second!.CompanyName);
        Assert.Null(second.CompanyAddress);
    }

    [Fact]
    public async Task Create_WithoutLines_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(Url, _validRequest with { Lines = [] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Lines", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_WithZeroQuantity_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            Url, _validRequest with { Lines = [new("Menu design", 0, 3000)] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithUnknownCustomer_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            Url, _validRequest with { CustomerId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_WhenDraft_ReplacesLines()
    {
        var invoice = await CreateInvoiceAsync();

        var response = await _client.PutAsJsonAsync(
            $"{Url}/{invoice.Id}", _validRequest with { Lines = [new("Logo", 2, 100)] });
        var updated = await _client.GetFromJsonAsync<InvoiceDto>(
            $"{Url}/{invoice.Id}", Json);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Logo", Assert.Single(updated!.Lines).Description);
        Assert.Equal(228m, updated.Total);
    }

    [Fact]
    public async Task Update_WhenSent_ReturnsConflict()
    {
        var invoice = await CreateInvoiceAsync();
        await _client.PostAsync($"{Url}/{invoice.Id}/send", null);

        var response = await _client.PutAsJsonAsync($"{Url}/{invoice.Id}", _validRequest);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithDueDateBeforeIssueDate_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            Url, _validRequest with { DueDate = new DateOnly(2026, 12, 19) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("DueDate", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Pay_OnlyWorksAfterSending()
    {
        var invoice = await CreateInvoiceAsync();
        var url = $"{Url}/{invoice.Id}";

        var early = await _client.PostAsync($"{url}/pay", null);
        await _client.PostAsync($"{url}/send", null);
        var paid = await _client.PostAsync($"{url}/pay", null);
        var updated = await _client.GetFromJsonAsync<InvoiceDto>(url, Json);

        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, paid.StatusCode);
        Assert.Equal(InvoiceStatus.Paid, updated!.Status);
        Assert.NotNull(updated.PaidDate);
    }

    [Fact]
    public async Task Delete_WhenDraft_RemovesInvoice()
    {
        var invoice = await CreateInvoiceAsync();

        var response = await _client.DeleteAsync($"{Url}/{invoice.Id}");
        var lookup = await _client.GetAsync($"{Url}/{invoice.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
    }

    private async Task<InvoiceDto> CreateInvoiceAsync()
    {
        var response = await _client.PostAsJsonAsync(Url, _validRequest);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<InvoiceDto>(Json))!;
    }
}