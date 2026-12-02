using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Dr.NutrizioNino.Api.ServiceAuth;

/// <summary>
/// Autentica gli endpoint <c>service/*</c> con l'header <c>X-Service-Key</c>. Chiave distinta da quella MCP:
/// photodrop può essere revocato senza toccare il server MCP. Il claim NameIdentifier vale <c>Service:OwnerId</c>.
/// </summary>
public sealed class ServiceApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<ServiceOptions> serviceOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ServiceApiKey";
    public const string PolicyName = "ServiceOnly";
    public const string HeaderName = "X-Service-Key";
    private const string ClientName = "service";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var config = serviceOptions.Value;
        if (!config.IsEnabled)
        {
            return Task.FromResult(AuthenticateResult.Fail("Service access disabled: Service:ApiKey or Service:OwnerId is not configured."));
        }

        if (!Request.Headers.TryGetValue(HeaderName, out var provided) || provided.Count != 1 || string.IsNullOrEmpty(provided[0]))
        {
            return Task.FromResult(AuthenticateResult.Fail("Missing service key."));
        }

        // Confronto a tempo costante su digest di lunghezza fissa: non rivela né il contenuto né la lunghezza della chiave.
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(config.ApiKey!));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(provided[0]!));
        if (!CryptographicOperations.FixedTimeEquals(expectedHash, providedHash))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid service key."));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, ClientName),
            new(ClaimTypes.NameIdentifier, config.OwnerId!.Value.ToString()),
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
