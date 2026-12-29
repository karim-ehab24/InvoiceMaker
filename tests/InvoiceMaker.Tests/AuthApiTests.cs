using System.Net;
using System.Net.Http.Json;
using InvoiceMaker.Application.Auth;
using InvoiceMaker.Application.Customers;
using InvoiceMaker.Application.Invoices;
using InvoiceMaker.Infrastructure.Identity;
using InvoiceMaker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceMaker.Tests;

[Collection(ApiCollection.Name)]
public sealed class AuthApiTests(ApiFactory factory)
{
    private const string Password = "a long test password";

    [Theory]
    [InlineData("/api/invoices")]
    [InlineData("/api/customers")]
    public async Task WithoutToken_ReturnsUnauthorized(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangedToken_ReturnsUnauthorized()
    {
        var session = await ReadSessionAsync(
            await factory.CreateClient().PostAsync("/api/auth/guest", null));
        var parts = session.Token.Split('.');
        var forged = session with { Token = $"{parts[0]}.{parts[1]}.{new string('A', 43)}" };

        var response = await factory.CreateClientFor(forged).GetAsync("/api/invoices");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RegisteredUser_KeepsDataAfterSigningInAgain()
    {
        var email = NewEmail();
        var first = factory.CreateClientFor(await RegisterAsync(factory.CreateClient(), email));
        await CreateInvoiceAsync(first);

        var login = await LoginAsync(email.ToUpperInvariant(), Password);
        var second = factory.CreateClientFor(await ReadSessionAsync(login));

        Assert.Single(await GetInvoicesAsync(second));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateClient(), email);

        var response = await LoginAsync(email, "not the password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_IsLocked()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateClient(), email);
        for (var i = 0; i < 5; i++) await LoginAsync(email, "not the password");

        var response = await LoginAsync(email, Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithTakenEmail_ReturnsConflict()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateClient(), email);

        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, Password));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", Password)]
    [InlineData("name@example.com", "short")]
    public async Task Register_WithInvalidDetails_ReturnsBadRequest(string email, string password)
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Users_CannotReachEachOthersData()
    {
        var owner = await factory.CreateGuestClientAsync();
        var stranger = await factory.CreateGuestClientAsync();
        var invoice = await CreateInvoiceAsync(owner);
        var url = $"/api/invoices/{invoice.Id}";

        Assert.Empty(await GetInvoicesAsync(stranger));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await stranger.PostAsync($"{url}/send", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await stranger.DeleteAsync($"/api/customers/{invoice.CustomerId}")).StatusCode);

        var response = await stranger.PostAsJsonAsync(
            "/api/invoices", InvoiceFor(invoice.CustomerId));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GuestWhoRegisters_KeepsInvoices()
    {
        var guest = await factory.CreateGuestClientAsync();
        await CreateInvoiceAsync(guest);

        var session = await RegisterAsync(guest, NewEmail());

        Assert.False(session.IsGuest);
        Assert.Single(await GetInvoicesAsync(factory.CreateClientFor(session)));
    }

    [Fact]
    public async Task Cleanup_DeletesOnlyExpiredGuests()
    {
        var expired = await factory.CreateGuestClientAsync();
        var expiredInvoice = await CreateInvoiceAsync(expired);
        var active = await factory.CreateGuestClientAsync();
        await CreateInvoiceAsync(active);
        var account = factory.CreateClientFor(
            await RegisterAsync(factory.CreateClient(), NewEmail()));
        var accountInvoice = await CreateInvoiceAsync(account);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Guid[] oldInvoices = [expiredInvoice.Id, accountInvoice.Id];
        var owners = db.Invoices.IgnoreQueryFilters()
            .Where(i => oldInvoices.Contains(i.Id)).Select(i => i.OwnerId);
        await db.Users.Where(u => owners.Contains(u.Id)).ExecuteUpdateAsync(
            set => set.SetProperty(u => u.CreatedAt, DateTimeOffset.UtcNow.AddDays(-2)));

        var deleted = await factory.Services.GetRequiredService<GuestCleanupService>()
            .DeleteExpiredGuestsAsync(CancellationToken.None);

        Assert.Equal(1, deleted);
        Assert.Empty(await GetInvoicesAsync(expired));
        Assert.Single(await GetInvoicesAsync(active));
        Assert.Single(await GetInvoicesAsync(account));
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private static SaveInvoiceRequest InvoiceFor(Guid customerId) =>
        new("Nile Design Studio", null, customerId, new DateOnly(2026, 12, 20), null, 0.14m,
            [new("Logo", 1, 100)]);

    private static async Task<AuthSession> RegisterAsync(HttpClient client, string email) =>
        await ReadSessionAsync(await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, Password)));

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, password));

    private static async Task<AuthSession> ReadSessionAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthSession>())!;
    }

    private static async Task<CreatedInvoice> CreateInvoiceAsync(HttpClient client)
    {
        var customer = await (await client.PostAsJsonAsync(
                "/api/customers", new SaveCustomerRequest("Nile Cafe", null)))
            .Content.ReadFromJsonAsync<CustomerDto>();
        var response = await client.PostAsJsonAsync("/api/invoices", InvoiceFor(customer!.Id));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedInvoice>())!;
    }

    private static async Task<List<CreatedInvoice>> GetInvoicesAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<CreatedInvoice>>("/api/invoices"))!;

    private sealed record CreatedInvoice(Guid Id, Guid CustomerId);
}
