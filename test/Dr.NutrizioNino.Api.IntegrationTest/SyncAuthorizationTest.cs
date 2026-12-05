using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Gli endpoint sync/* (X-Device-Key) e device-tokens (JWT) rifiutano le chiamate anonime con 401
/// prima di raggiungere l'handler. Nessun accesso al DB: l'handler del dispositivo scarta l'header assente o malformato
/// prima di interrogare DeviceTokens.
/// </summary>
public class SyncAuthorizationTest(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AnyId = "00000000-0000-0000-0000-000000000001";

    public static TheoryData<string, string> SyncEndpoints => new()
    {
        { "GET", "api/v1/sync/lookups" },
        { "GET", "api/v1/sync/foods" },
        { "GET", "api/v1/sync/recipes?since=2026-12-01T00:00:00Z&page=0" },
        { "GET", "api/v1/sync/diary" },
        { "POST", "api/v1/sync/diary" },
        { "POST", "api/v1/sync/recipes" },
    };

    public static TheoryData<string, string> DeviceTokenEndpoints => new()
    {
        { "GET", "api/v1/device-tokens" },
        { "POST", "api/v1/device-tokens" },
        { "DELETE", $"api/v1/device-tokens/{AnyId}" },
    };

    [Theory]
    [MemberData(nameof(SyncEndpoints))]
    public async Task SyncEndpoint_WithoutDeviceKey_IsRejectedWith401Async(string method, string url)
    {
        using var response = await SendAsync(method, url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(SyncEndpoints))]
    public async Task SyncEndpoint_WithMalformedDeviceKey_IsRejectedWith401Async(string method, string url)
    {
        // Oltre la lunghezza massima l'header non può essere un token: respinto prima del DB.
        using var response = await SendAsync(method, url, ("X-Device-Key", new string('k', 500)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(SyncEndpoints))]
    public async Task SyncEndpoint_RejectsServiceMcpAndBearerCredentialsAsync(string method, string url)
    {
        // Né la chiave di servizio, né quella MCP, né un JWT aprono gli endpoint del dispositivo.
        using var response = await SendAsync(
            method, url, ("X-Service-Key", new string('k', 40)), ("X-Api-Key", new string('k', 40)), ("Authorization", "Bearer abc"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(DeviceTokenEndpoints))]
    public async Task DeviceTokenEndpoint_WithoutJwt_IsRejectedWith401Async(string method, string url)
    {
        using var response = await SendAsync(method, url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(DeviceTokenEndpoints))]
    public async Task DeviceTokenEndpoint_WithDeviceKey_IsStillRejectedWith401Async(string method, string url)
    {
        // Un token di dispositivo non può generare né revocare dispositivi: serve l'utente (JWT).
        using var response = await SendAsync(method, url, ("X-Device-Key", new string('k', 500)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsync(string method, string url, params (string Name, string Value)[] headers)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { name = "Pixel" });
        }

        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        return await client.SendAsync(request);
    }
}
