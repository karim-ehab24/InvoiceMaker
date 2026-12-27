using InvoiceMaker.Application.Invoices;
using Microsoft.Extensions.DependencyInjection;
using InvoiceMaker.Application.Customers;

namespace InvoiceMaker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<InvoiceService>();
        services.AddScoped<CustomerService>();
        return services;
    }
}