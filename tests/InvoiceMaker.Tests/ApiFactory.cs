using System.Net.Http.Headers;
using System.Net.Http.Json;
using InvoiceMaker.Application.Auth;
using InvoiceMaker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace InvoiceMaker.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestDatabase = "invoicemaker_tests";

    public async Task<HttpClient> CreateGuestClientAsync()
    {
        var response = await CreateClient().PostAsync("/api/auth/guest", null);
        response.EnsureSuccessStatusCode();
        return CreateClientFor((await response.Content.ReadFromJsonAsync<AuthSession>())!);
    }

    public HttpClient CreateClientFor(AuthSession session)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.Token);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", "a-key-that-is-only-ever-used-by-the-tests");
        builder.ConfigureServices((context, services) =>
        {
            var connectionString = new NpgsqlConnectionStringBuilder(
                context.Configuration.GetConnectionString("InvoiceMaker"))
            {
                Database = TestDatabase
            }.ConnectionString;

            services.ConfigureDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var database = scope.ServiceProvider
            .GetRequiredService<AppDbContext>().Database;

        if (database.GetDbConnection().Database != TestDatabase)
        {
            throw new InvalidOperationException("Tests must use the test database.");
        }

        database.EnsureDeleted();
        database.Migrate();
        return host;
    }
}