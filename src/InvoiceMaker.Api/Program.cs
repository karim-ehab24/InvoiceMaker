using System.Text.Json.Serialization;
using InvoiceMaker.Api.Auth;
using InvoiceMaker.Api.Endpoints;
using InvoiceMaker.Api.OpenApi;
using InvoiceMaker.Application;
using InvoiceMaker.Application.Abstractions;
using InvoiceMaker.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("InvoiceMaker")
    ?? throw new InvalidOperationException(
        "Connection string 'InvoiceMaker' is missing.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddAccounts(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer<BearerSecurityTransformer>());
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));


var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
        options.AddPreferredSecuritySchemes(BearerSecurityTransformer.SchemeName));
}

app.MapAuthEndpoints();
app.MapInvoiceEndpoints();
app.MapCustomerEndpoints();

app.Run();