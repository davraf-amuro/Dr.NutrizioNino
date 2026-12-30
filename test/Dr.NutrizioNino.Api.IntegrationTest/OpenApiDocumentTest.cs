using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Il documento OpenAPI che alimenta Scalar si genera per intero. Un'entità EF usata come body o risposta di un endpoint
/// lo fa fallire con 500, perché le navigazioni superano la profondità massima di System.Text.Json: usare un DTO.
/// Il documento non dipende dal database, che può anche non essere raggiungibile.
/// </summary>
public class OpenApiDocumentTest(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task OpenApiDocument_IsGeneratedWithAllCatalogUpdatesAsync()
    {
        // Documento e Scalar sono esposti solo in Development.
        using var development = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = development.CreateClient();

        using var response = await client.GetAsync("openapi/v1.json");
        var content = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, content);
        using var document = JsonDocument.Parse(content);
        var paths = document.RootElement.GetProperty("paths");
        foreach (var catalog in new[] { "brands", "categories", "nutrients", "supermarkets", "unitsOfMeasures" })
        {
            Assert.True(paths.GetProperty($"/api/v1/{catalog}/{{id}}").TryGetProperty("put", out _), catalog);
        }
    }
}
