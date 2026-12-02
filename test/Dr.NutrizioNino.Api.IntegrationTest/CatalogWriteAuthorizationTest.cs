using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Le scritture sui cataloghi e le operazioni di ricalcolo delle ricette richiedono un utente autenticato:
/// una chiamata anonima viene respinta con 401 prima di raggiungere l'handler (nessun accesso al DB).
/// </summary>
public class CatalogWriteAuthorizationTest(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AnyId = "00000000-0000-0000-0000-000000000001";

    public static TheoryData<string, string> AnonymousWrites => new()
    {
        { "POST", "api/v1/supermarkets" },
        { "PUT", $"api/v1/supermarkets/{AnyId}" },
        { "DELETE", $"api/v1/supermarkets/{AnyId}" },
        { "POST", "api/v1/categories" },
        { "PUT", $"api/v1/categories/{AnyId}" },
        { "DELETE", $"api/v1/categories/{AnyId}" },
        { "POST", "api/v1/nutrients" },
        { "PUT", $"api/v1/nutrients/{AnyId}" },
        { "DELETE", $"api/v1/nutrients/{AnyId}" },
        { "POST", "api/v1/unitsOfMeasures" },
        { "PUT", $"api/v1/unitsOfMeasures/{AnyId}" },
        { "DELETE", $"api/v1/unitsOfMeasures/{AnyId}" },
        { "POST", $"api/v1/recipes/{AnyId}/recalculate" },
        { "POST", "api/v1/recipes/recalculate-stale" },
        { "PATCH", $"api/v1/recipes/{AnyId}/quantity" },
    };

    [Theory]
    [MemberData(nameof(AnonymousWrites))]
    public async Task AnonymousWrite_IsRejectedWith401Async(string method, string url)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(new { name = "test" })
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("api/v1/supermarkets")]
    [InlineData("api/v1/categories")]
    public async Task AnonymousRead_IsNotRejectedByAuthorizationAsync(string url)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(url);

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
