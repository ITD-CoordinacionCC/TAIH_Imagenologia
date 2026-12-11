using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace TAIH_Imagenologia.Api.Auth;

/// <summary>Guarda los tickets OIDC en memoria para que la cookie solo transporte un identificador opaco.</summary>
public sealed class InMemoryOidcTicketStore : ITicketStore
{
    private readonly ConcurrentDictionary<string, AuthenticationTicket> _tickets = new();

    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        EliminarExpirados();
        var key = Guid.NewGuid().ToString("N");
        _tickets[key] = ticket;
        return Task.FromResult(key);
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        EliminarExpirados();
        _tickets[key] = ticket;
        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        if (!_tickets.TryGetValue(key, out var ticket))
            return Task.FromResult<AuthenticationTicket?>(null);

        if (ticket.Properties.ExpiresUtc is { } expires && expires <= DateTimeOffset.UtcNow)
        {
            _tickets.TryRemove(key, out _);
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        return Task.FromResult<AuthenticationTicket?>(ticket);
    }

    public Task RemoveAsync(string key)
    {
        _tickets.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    private void EliminarExpirados()
    {
        var ahora = DateTimeOffset.UtcNow;
        foreach (var (key, ticket) in _tickets)
            if (ticket.Properties.ExpiresUtc is { } expires && expires <= ahora)
                _tickets.TryRemove(key, out _);
    }
}
