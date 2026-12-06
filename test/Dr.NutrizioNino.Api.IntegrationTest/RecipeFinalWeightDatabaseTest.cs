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

    private sealed record Seed(Guid NutrientId, Guid DoughId, Guid CheeseId)
    {
        public List<RecipeIngredientDto> Ingredients => [new(DoughId, 250m), new(CheeseId, 100m)];
    }

    // Impasto 200 e mozzarella 250 per 100 g: la ricetta da 250 + 100 g vale 750 in totale
    private static async Task<Seed> SeedAsync(DrNutrizioNinoContext context)
    {
        var unitId = Constants.GetDefaultUnitOfMeasure();
        var seed = new Seed(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        context.UnitsOfMeasures!.Add(new UnitOfMeasure { Id = unitId, Name = "grammo", Abbreviation = "g" });
        context.Nutrients!.Add(new Nutrient { Id = seed.NutrientId, Name = "Energia test", DefaultUnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = seed.DoughId, Name = "Impasto", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = seed.CheeseId, Name = "Mozzarella", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = seed.DoughId, NutrientId = seed.NutrientId, UnitOfMeasureId = unitId, Quantity = 200 });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = seed.CheeseId, NutrientId = seed.NutrientId, UnitOfMeasureId = unitId, Quantity = 250 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return seed;
    }

    private static RecipeService NewService(DrNutrizioNinoContext context) =>
        new(new DrRepository(context), NullLogger<RecipeService>.Instance);

    private static async Task<RecipeDetailDto> CreateAsync(RecipeService service, Seed seed, decimal? cookedWeight)
    {
        var (detail, error) = await service.CreateRecipeAsync(new CreateRecipeDto("Pizza", seed.Ingredients, cookedWeight));
        Assert.Null(error);
        Assert.NotNull(detail);
        return detail;
    }

    private static void AssertRecipe(RecipeDetailDto? detail, decimal weight, decimal? cookedWeight, decimal total)
    {
        Assert.NotNull(detail);
        Assert.Equal(weight, detail.WeightGrams);
        Assert.Equal(cookedWeight, detail.CookedWeightGrams);
        Assert.Equal(total, Assert.Single(detail.Nutrients).Quantity);
    }

    [Theory]
    [InlineData(null, 350)]
    [InlineData(300, 300)]
    public async Task Create_CookedWeight_KeepsTotalNutrientsAsync(int? cookedWeight, int expectedWeight)
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var detail = await CreateAsync(NewService(context), await SeedAsync(context), cookedWeight);

        AssertRecipe(detail, expectedWeight, cookedWeight, 750m);
    }

    [Theory]
    [InlineData(null, 350)]
    [InlineData(300, 300)]
    public async Task RecalculateStale_AfterFoodChange_KeepsCookedWeightAsync(int? cookedWeight, int expectedWeight)
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var service = NewService(context);
        var recipe = await CreateAsync(service, seed, cookedWeight);

        // Mozzarella corretta da 250 a 300 per 100 g: il totale sale di 50
        await context.FoodsNutrients!.Where(n => n.FoodId == seed.CheeseId).ExecuteUpdateAsync(s => s.SetProperty(n => n.Quantity, 300m));
        await new DrRepository(context).MarkRecipesStaleByFoodIdAsync(seed.CheeseId);
        context.ChangeTracker.Clear();

        Assert.Equal(1, await service.RecalculateAllStaleRecipesAsync());
        AssertRecipe(await service.GetRecipeDetailAsync(recipe.Id), expectedWeight, cookedWeight, 800m);
    }

    [Theory]
    [InlineData(null, 350)]
    [InlineData(280, 280)]
    public async Task Update_ReplacesOrRemovesCookedWeightAsync(int? newCookedWeight, int expectedWeight)
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var service = NewService(context);
        var recipe = await CreateAsync(service, seed, 300m);

        var (_, detail, error) = await service.UpdateRecipeAsync(recipe.Id, new UpdateRecipeRequest("Pizza", seed.Ingredients, newCookedWeight));

        Assert.Null(error);
        AssertRecipe(detail, expectedWeight, newCookedWeight, 750m);
    }

    [Theory]
    [InlineData(null, 350)]
    [InlineData(300, 300)]
    public async Task Clone_CopiesCookedWeightAsync(int? cookedWeight, int expectedWeight)
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var service = NewService(context);
        var recipe = await CreateAsync(service, await SeedAsync(context), cookedWeight);

        var (found, clone, error) = await service.CloneRecipeAsync(recipe.Id, ownerId: null);

        Assert.True(found);
        Assert.Null(error);
        Assert.NotEqual(recipe.Id, clone!.Id);
        AssertRecipe(clone, expectedWeight, cookedWeight, 750m);
    }

    [Fact]
    public async Task Rescale_ThenRecalculate_RestoresCookedWeightAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var service = NewService(context);
        var recipe = await CreateAsync(service, await SeedAsync(context), 300m);

        await service.UpdateWeightAsync(recipe.Id, 150m, recalculate: false);
        AssertRecipe(await service.GetRecipeDetailAsync(recipe.Id), 150m, 300m, 375m);

        await service.RecalculateRecipeAsync(recipe.Id);
        AssertRecipe(await service.GetRecipeDetailAsync(recipe.Id), 300m, 300m, 750m);
    }
}
