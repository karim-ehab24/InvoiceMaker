namespace InvoiceMaker.Application.Auth;

public sealed record AuthSession(
    string Token, DateTimeOffset ExpiresAt, string? Email, bool IsGuest);
