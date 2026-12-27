# Invoice Maker

Create, print and track invoices. Registered users keep their invoices; guests lose theirs when the tab closes.

Built with .NET 10, Blazor, minimal APIs, EF Core and PostgreSQL.

## Run it

1. Create `src/InvoiceMaker.Api/appsettings.Development.json`:

   ```json
   {
     "ConnectionStrings": {
       "InvoiceMaker": "Host=localhost;Database=invoicemaker;Username=postgres;Password=YOUR_PASSWORD"
     },
     "Jwt": {
       "Key": "a random string of at least 32 characters"
     }
   }
   ```

2. Create the database (needs the `dotnet-ef` tool):

   ```
   dotnet ef database update --project src/InvoiceMaker.Infrastructure --startup-project src/InvoiceMaker.Api
   ```

3. Start the API and the app in two terminals:

   ```
   dotnet run --project src/InvoiceMaker.Api
   dotnet run --project InvoiceMaker
   ```

App: http://localhost:5117. API docs: http://localhost:5062/scalar.
