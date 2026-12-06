using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Peso finale (cotto) di una ricetta su SQL Server reale: i nutrienti totali non devono cambiare: database temporaneo creato da
/// EnsureCreated (quindi dalla configurazione EF) ed eliminato a fine test. Senza SQL Server locale il test esce con
/// esito verde e scrive il motivo nell'output (xUnit 2.9 non ha lo skip dinamico). Non tocca il database applicativo.
/// </summary>
public sealed class RecipeFinalWeightDatabaseTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";

    private readonly string _databaseName = $"DrNutrizioNino_FinalWeightTest_{Guid.NewGuid():N}";
    private bool _available;

    private string DatabaseConnection => $"{ServerConnection};Database={_databaseName}";

    async Task IAsyncLifetime.InitializeAsync()
    {
        try
        {
            await using var context = NewContext();
            await context.Database.EnsureCreatedAsync();
            _available = true;
        }
        catch (SqlException)
        {
            _available = false;
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (!_available)
        {
            return;
        }

        SqlConnection.ClearAllPools();
        await using var connection = new SqlConnection(ServerConnection);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}];";
        await command.ExecuteNonQueryAsync();
    }

    private DrNutrizioNinoContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DrNutrizioNinoContext>()
            .UseSqlServer(DatabaseConnection)
            .AddInterceptors(new SyncTimestampInterceptor())
            .Options;
        return new DrNutrizioNinoContext(options, NullLoggerFactory.Instance);
    }

    private bool IsUnavailable()
    {
        if (!_available)
        {
            output.WriteLine("SALTATO: SQL Server locale non raggiungibile, il test non ha verificato nulla.");
        }

        return !_available;
    }

    [Theory]
    [InlineData(null, 350)]
    [InlineData(300, 300)]
    public async Task CreateRecipe_FinalWeight_KeepsTotalNutrientsAsync(int? finalWeight, int expectedWeight)
    {
        if (IsUnavailable())
        {
            return;
        }

        var unitId = Constants.GetDefaultUnitOfMeasure();
        var nutrientId = Guid.NewGuid();
        Guid doughId = Guid.NewGuid(), cheeseId = Guid.NewGuid();
        await using var context = NewContext();
        if (!await context.UnitsOfMeasures!.AnyAsync(u => u.Id == unitId))
        {
            context.UnitsOfMeasures!.Add(new UnitOfMeasure { Id = unitId, Name = "grammo", Abbreviation = "g" });
        }

        context.Add(new Nutrient { Id = nutrientId, Name = "Energia test", DefaultUnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = doughId, Name = "Impasto", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = cheeseId, Name = "Mozzarella", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.Add(new FoodNutrient { FoodId = doughId, NutrientId = nutrientId, UnitOfMeasureId = unitId, Quantity = 200 });
        context.Add(new FoodNutrient { FoodId = cheeseId, NutrientId = nutrientId, UnitOfMeasureId = unitId, Quantity = 250 });
        await context.SaveChangesAsync();

        var service = new RecipeService(new DrRepository(context), NullLogger<RecipeService>.Instance);
        var dto = new CreateRecipeDto("Pizza", [new(doughId, 250m), new(cheeseId, 100m)]);
        var (detail, error) = await service.CreateRecipeWithIdAsync(dto, ownerId: null, recipeId: null, finalWeight);

        Assert.Null(error);
        Assert.NotNull(detail);
        Assert.Equal(expectedWeight, detail.WeightGrams);
        Assert.Equal(750m, Assert.Single(detail.Nutrients).Quantity);
    }
}
