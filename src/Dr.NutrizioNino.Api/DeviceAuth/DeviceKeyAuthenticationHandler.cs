using System.Security.Claims;
using System.Text.Encodings.Web;
using Dr.NutrizioNino.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dr.NutrizioNino.Api.DeviceAuth;

/// <summary>
/// Autentica gli endpoint <c>sync/*</c> con l'header <c>X-Device-Key</c>: il token del dispositivo (app Android)
/// è confrontato per hash SHA-256 con <c>DeviceTokens</c>. Il claim NameIdentifier è l'utente proprietario del
/// token, il claim Name il nome del dispositivo. Un token revocato o sconosciuto non autentica.
/// </summary>
public sealed class DeviceKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IDbContextFactory<DrNutrizioNinoContext> contextFactory,
    TimeProvider timeProvider)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DeviceKey";
    public const string PolicyName = "DeviceOnly";
    public const string HeaderName = "X-Device-Key";

    /// <summary>LastUsedAt si aggiorna al massimo una volta ogni questo intervallo, per non scrivere a ogni richiesta.</summary>
    private static readonly TimeSpan _lastUsedRefreshInterval = TimeSpan.FromMinutes(5);

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var provided)
            || provided.Count != 1
            || string.IsNullOrEmpty(provided[0])
            || provided[0]!.Length > DeviceTokenHasher.MaxTokenLength)
        {
            return AuthenticateResult.Fail("Missing or malformed device key.");
        }

        // Il confronto avviene sull'hash tramite l'indice univoco: il token in chiaro non tocca mai il DB.
        var hash = DeviceTokenHasher.Hash(provided[0]!);
        var ct = Context.RequestAborted;
        await using var context = await contextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

        var token = await context.DeviceTokens!
            .AsNoTracking()
            .Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .Select(t => new { t.Id, t.UserId, t.Name, t.LastUsedAt })
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
        if (token is null)
        {
            return AuthenticateResult.Fail("Invalid or revoked device key.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (token.LastUsedAt is null || now - token.LastUsedAt.Value >= _lastUsedRefreshInterval)
        {
            // Aggiornamento mirato (ExecuteUpdate): nessun tracciamento, nessun effetto sugli interceptor di sync
            await context.DeviceTokens!
                .Where(t => t.Id == token.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.LastUsedAt, now), ct)
                .ConfigureAwait(false);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, token.Name),
            new(ClaimTypes.NameIdentifier, token.UserId.ToString()),
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }
}
