using Microsoft.AspNetCore.Identity;

namespace InvoiceMaker.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public AppUser() => Id = Guid.CreateVersion7();

    public bool IsGuest { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}
