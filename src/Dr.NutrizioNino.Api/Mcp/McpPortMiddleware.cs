using Microsoft.Extensions.Options;

namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>
/// Con <see cref="McpOptions.Port"/> impostata, l'endpoint MCP esiste solo su quella porta: sulle altre risponde 404,
/// anche con la chiave giusta. Confronta la porta reale della connessione, non l'header <c>Host</c>, che il client può falsificare.
/// </summary>
public sealed class McpPortMiddleware(RequestDelegate next, IOptions<McpOptions> mcpOptions, ILogger<McpPortMiddleware> logger)
{
    public Task InvokeAsync(HttpContext context)
    {
        var allowedPort = mcpOptions.Value.Port;
        var localPort = context.Connection.LocalPort;
        if (allowedPort is null || allowedPort == localPort || !context.Request.Path.StartsWithSegments(McpOptions.EndpointPath))
        {
            return next(context);
        }

        logger.LogWarning("MCP request rejected on port {LocalPort}: only port {AllowedPort} is allowed. Client: {ClientIp}",
            localPort, allowedPort, context.Connection.RemoteIpAddress);
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }
}
