using System.Security.Claims;
using InvoiceMaker.Application.Abstractions;

namespace InvoiceMaker.Api.Auth;

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid Id =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var id)
            ? id
            : Guid.Empty;
}
