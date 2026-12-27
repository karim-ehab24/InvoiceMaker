using InvoiceMaker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceMaker.Infrastructure.Identity;

public sealed class GuestCleanupService(
    IServiceScopeFactory scopeFactory,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider,
    ILogger<GuestCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await DeleteExpiredGuestsAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Deleting expired guests failed");
            }
        }
    }

    public async Task<int> DeleteExpiredGuestsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cutoff = timeProvider.GetUtcNow().AddHours(-(options.Value.LifetimeHours + 1));
        var guests = db.Users.Where(u => u.IsGuest && u.CreatedAt < cutoff);
        var guestIds = guests.Select(u => u.Id);

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Invoices.IgnoreQueryFilters()
            .Where(i => guestIds.Contains(i.OwnerId))
            .ExecuteDeleteAsync(cancellationToken);
        await db.Customers.IgnoreQueryFilters()
            .Where(c => guestIds.Contains(c.OwnerId))
            .ExecuteDeleteAsync(cancellationToken);
        var deleted = await guests.ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return deleted;
    }
}
