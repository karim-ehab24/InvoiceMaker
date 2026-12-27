namespace InvoiceMaker.Application.Auth;

public enum AuthError
{
    InvalidCredentials,
    LockedOut,
    EmailTaken,
    Rejected
}

public sealed record AuthResult(AuthSession? Session, AuthError? Error)
{
    public static AuthResult Success(AuthSession session) => new(session, null);
    public static AuthResult Failure(AuthError error) => new(null, error);
}
