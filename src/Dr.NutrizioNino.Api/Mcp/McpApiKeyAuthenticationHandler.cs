using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>
/// Autentica le richieste all'endpoint MCP con l'header <c>X-Api-Key</c>. Schema separato dal JWT degli utenti:
/// si applica solo dove lo richiede la policy <see cref="PolicyName"/>.
/// </summary>
public sealed class McpApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<McpOptions> mcpOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpApiKey";
    public const string PolicyName = "McpApiKey";
    public const string HeaderName = "X-Api-Key";
    private const string ClientName = "mcp";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var config = mcpOptions.Value;
        if (!config.IsEnabled)
        {
            return Task.FromResult(AuthenticateResult.Fail("MCP disabled: Mcp:ApiKey is not configured."));
        }

        if (!Request.Headers.TryGetValue(HeaderName, out var provided) || provided.Count != 1 || string.IsNullOrEmpty(provided[0]))
        {
            return Task.FromResult(AuthenticateResult.Fail("Missing API key."));
        }

        // Confronto a tempo costante su digest di lunghezza fissa: non rivela né il contenuto né la lunghezza della chiave.
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(config.ApiKey!));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(provided[0]!));
        if (!CryptographicOperations.FixedTimeEquals(expectedHash, providedHash))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
        }

        var claims = new List<Claim> { new(ClaimTypes.Name, ClientName) };
        if (config.OwnerId is { } ownerId)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, ownerId.ToString()));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
