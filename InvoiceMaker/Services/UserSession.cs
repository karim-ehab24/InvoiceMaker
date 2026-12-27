using System.Security.Cryptography;
using InvoiceMaker.Application.Auth;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace InvoiceMaker.Services;

public sealed class UserSession(
    ProtectedSessionStorage tabStorage,
    ProtectedLocalStorage browserStorage,
    TimeProvider timeProvider)
{
    private const string StorageKey = "session";

    public event Action? Changed;

    public bool IsLoaded { get; private set; }
    public AuthSession? Current { get; private set; }
    public string? Notice { get; private set; }

    public async Task LoadAsync()
    {
        Current = await ReadAsync(tabStorage) ?? await ReadAsync(browserStorage);
        IsLoaded = true;
        Changed?.Invoke();
    }

    public async Task SignInAsync(AuthSession session)
    {
        if (session.IsGuest)
        {
            await tabStorage.SetAsync(StorageKey, session);
        }
        else
        {
            await browserStorage.SetAsync(StorageKey, session);
            await tabStorage.DeleteAsync(StorageKey);
        }

        Current = session;
        Notice = null;
        Changed?.Invoke();
    }

    public async Task SignOutAsync(string? notice = null)
    {
        ProtectedBrowserStorage storage =
            Current is { IsGuest: true } ? tabStorage : browserStorage;
        await storage.DeleteAsync(StorageKey);

        Current = null;
        Notice = notice;
        Changed?.Invoke();
    }

    private async Task<AuthSession?> ReadAsync(ProtectedBrowserStorage storage)
    {
        try
        {
            var stored = await storage.GetAsync<AuthSession>(StorageKey);
            if (stored.Value is { } session && session.ExpiresAt > timeProvider.GetUtcNow())
            {
                return session;
            }
        }
        catch (CryptographicException)
        {
        }

        await storage.DeleteAsync(StorageKey);
        return null;
    }
}
