using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Gli endpoint di servizio (X-Service-Key), i problemi (admin) e il diario (utente) rifiutano le chiamate
/// anonime con 401 prima di raggiungere l'handler: nessun accesso al DB.
/// </summary>
public class ServiceAndDiaryAuthorizationTest(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AnyId = "00000000-0000-0000-0000-000000000001";
    private const string AnyDay = "2026-12-01";

    public static TheoryData<string, string> ServiceEndpoints => new()
    {
        { "GET", "api/v1/service/lookups/supermarkets" },
        { "GET", "api/v1/service/lookups/foods" },
        { "GET", "api/v1/service/lookups/sections" },
        { "POST", "api/v1/service/diary/entries" },
    };

    public static TheoryData<string, string> JwtEndpoints => new()
    {
        { "GET", "api/v1/food-issues" },
        { "GET", "api/v1/food-issues/open-counts" },
        { "POST", $"api/v1/food-issues/{AnyId}/resolve" },
        { "GET", $"api/v1/diary?day={AnyDay}" },
        { "GET", $"api/v1/diary/totals?day={AnyDay}" },
        { "GET", $"api/v1/diary/day?day={AnyDay}" },
        { "GET", "api/v1/diary/unresolved" },
        { "GET", $"api/v1/diary/days?from={AnyDay}&to={AnyDay}" },
        { "GET", $"api/v1/diary/analysis?days={AnyDay}" },
        { "POST", "api/v1/diary/entries" },
        { "PUT", $"api/v1/diary/entries/{AnyId}" },
        { "DELETE", $"api/v1/diary/entries/{AnyId}" },
    };

    [Theory]
    [MemberData(nameof(ServiceEndpoints))]
    public async Task ServiceEndpoint_WithoutServiceKey_IsRejectedWith401Async(string method, string url)
    {
        using var response = await SendAsync(method, url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ServiceEndpoints))]
    public async Task ServiceEndpoint_WithWrongKey_IsRejectedWith401Async(string method, string url)
    {
        // Nei test Service:ApiKey non è configurata: qualunque chiave, anche ben formata, viene respinta.
        using var response = await SendAsync(method, url, ("X-Service-Key", new string('k', 40)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ServiceEndpoints))]
    public async Task ServiceEndpoint_RejectsTheMcpKeyAndBearerHeadersAsync(string method, string url)
    {
        // La chiave MCP e l'header Authorization non aprono gli endpoint di servizio.
        using var response = await SendAsync(method, url, ("X-Api-Key", new string('k', 40)), ("Authorization", "Bearer abc"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(JwtEndpoints))]
    public async Task JwtEndpoint_WithoutToken_IsRejectedWith401Async(string method, string url)
    {
        using var response = await SendAsync(method, url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(JwtEndpoints))]
    public async Task JwtEndpoint_WithServiceKey_IsStillRejectedWith401Async(string method, string url)
    {
        // La chiave di servizio non vale come utente: gli endpoint JWT accettano solo il token.
        using var response = await SendAsync(method, url, ("X-Service-Key", new string('k', 40)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsync(string method, string url, params (string Name, string Value)[] headers)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { id = AnyId, grams = 80 });
        }

        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        return await client.SendAsync(request);
    }
}
