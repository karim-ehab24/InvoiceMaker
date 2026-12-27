namespace InvoiceMaker.Application.Auth;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginRequest request);

    Task<AuthResult> RegisterAsync(RegisterRequest request);

    Task<AuthResult> StartGuestSessionAsync();
}
