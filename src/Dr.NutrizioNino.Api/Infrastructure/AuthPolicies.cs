namespace Dr.NutrizioNino.Api.Infrastructure;

/// <summary>Nomi delle policy di autorizzazione condivise da registrazione (Program), endpoint e documento OpenAPI.</summary>
public static class AuthPolicies
{
    /// <summary>Solo ruolo Admin (backoffice).</summary>
    public const string AdminOnly = "AdminOnly";
}
