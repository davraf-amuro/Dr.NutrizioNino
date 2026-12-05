using Dr.NutrizioNino.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>Il DbContext registrato dall'API deve ritentare sui guasti transitori di SQL Server.</summary>
public class SqlResilienceTest(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task RegisteredDbContext_RetriesOnFailureAsync()
    {
        var contextFactory = factory.Services.GetRequiredService<IDbContextFactory<DrNutrizioNinoContext>>();

        await using var context = await contextFactory.CreateDbContextAsync();

        Assert.True(context.Database.CreateExecutionStrategy().RetriesOnFailure);
    }
}
