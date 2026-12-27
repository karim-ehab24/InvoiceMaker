using InvoiceMaker.Application.Abstractions;
using InvoiceMaker.Application.Auth;
using Microsoft.AspNetCore.Identity;

namespace InvoiceMaker.Infrastructure.Identity;

internal sealed class AuthService(
    UserManager<AppUser> users,
    TokenService tokens,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IAuthService
{
    public async Task<AuthResult> LoginAsync(LoginRequest request)
    {
        var user = await users.FindByNameAsync(request.Email.Trim());
        if (user is null) return AuthResult.Failure(AuthError.InvalidCredentials);
        if (await users.IsLockedOutAsync(user)) return AuthResult.Failure(AuthError.LockedOut);

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return AuthResult.Failure(AuthError.InvalidCredentials);
        }

        await users.ResetAccessFailedCountAsync(user);
        return AuthResult.Success(tokens.CreateSession(user));
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var guest = await users.FindByIdAsync(currentUser.Id.ToString());
        AppUser user;
        IdentityResult result;

        if (guest is { IsGuest: true })
        {
            user = guest;
            user.UserName = email;
            user.Email = email;
            user.IsGuest = false;
            result = await users.AddPasswordAsync(user, request.Password);
        }
        else
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                CreatedAt = timeProvider.GetUtcNow()
            };
            result = await users.CreateAsync(user, request.Password);
        }

        if (result.Succeeded) return AuthResult.Success(tokens.CreateSession(user));

        var emailTaken = result.Errors.Any(
            e => e.Code == nameof(IdentityErrorDescriber.DuplicateUserName));
        return AuthResult.Failure(emailTaken ? AuthError.EmailTaken : AuthError.Rejected);
    }

    public async Task<AuthResult> StartGuestSessionAsync()
    {
        var user = new AppUser { IsGuest = true, CreatedAt = timeProvider.GetUtcNow() };
        user.UserName = $"guest-{user.Id}";

        var result = await users.CreateAsync(user);
        return result.Succeeded
            ? AuthResult.Success(tokens.CreateSession(user))
            : AuthResult.Failure(AuthError.Rejected);
    }
}
