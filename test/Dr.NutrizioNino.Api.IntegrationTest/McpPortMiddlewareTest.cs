using Dr.NutrizioNino.Api.Mcp;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

/// <summary>/mcp esiste solo sulla porta configurata; gli altri percorsi non sono toccati.</summary>
[Trait("Category", "Unit")]
public class McpPortMiddlewareTest
{
    private const int McpPort = 8082;
    private const int ApiPort = 8080;

    [Theory]
    [InlineData("/mcp")]
    [InlineData("/MCP")]
    [InlineData("/mcp/")]
    [InlineData("/mcp/sse")]
    public async Task McpPath_OnAnotherPort_Returns404Async(string path)
    {
        var (nextCalled, status) = await InvokeAsync(path, ApiPort, McpPort);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status404NotFound, status);
    }

    [Fact]
    public async Task McpPath_OnAnotherPortWithForgedHost_Returns404Async()
    {
        var (nextCalled, status) = await InvokeAsync("/mcp", ApiPort, McpPort, host: $"localhost:{McpPort}");

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status404NotFound, status);
    }

    [Theory]
    [InlineData("/mcp", McpPort, McpPort)]
    [InlineData("/mcp", ApiPort, null)]
    [InlineData("/api/v1/status", ApiPort, McpPort)]
    [InlineData("/mcpx", ApiPort, McpPort)]
    public async Task AllowedRequest_ReachesTheNextMiddlewareAsync(string path, int localPort, int? configuredPort)
    {
        var (nextCalled, _) = await InvokeAsync(path, localPort, configuredPort);

        Assert.True(nextCalled);
    }

    private static async Task<(bool NextCalled, int Status)> InvokeAsync(string path, int localPort, int? configuredPort, string host = "localhost")
    {
        var nextCalled = false;
        var middleware = new McpPortMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(new McpOptions { Port = configuredPort }),
            NullLogger<McpPortMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Host = new HostString(host);
        context.Connection.LocalPort = localPort;

        await middleware.InvokeAsync(context);
        return (nextCalled, context.Response.StatusCode);
    }
}
