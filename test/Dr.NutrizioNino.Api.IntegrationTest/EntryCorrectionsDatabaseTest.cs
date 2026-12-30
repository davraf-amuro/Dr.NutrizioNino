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
/// Diario (idempotenza di AddEntryAsync, da cui l'endpoint sceglie 201/200) e modifica quantità delle simulazioni
/// (scala la copia, non rilegge la sorgente) su SQL Server reale: database temporaneo creato da EnsureCreated ed
/// eliminato a fine test. Senza SQL Server locale i test escono verdi e scrivono il motivo nell'output.
/// </summary>
public sealed class EntryCorrectionsDatabaseTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";

    private readonly string _databaseName = $"DrNutrizioNino_EntryCorrectionsTest_{Guid.NewGuid():N}";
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

    private static async Task<Guid> SeedUserAsync(DrNutrizioNinoContext context)
    {
        var userId = Guid.NewGuid();
        context.Users.Add(new ApplicationUser { Id = userId, UserName = $"u{userId:N}", NormalizedUserName = $"U{userId:N}", Email = $"u{userId:N}@example.test" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return userId;
    }

    private static DiaryService NewDiaryService(DrNutrizioNinoContext context)
    {
        var repository = new DrRepository(context);
        return new DiaryService(repository, new RecipeService(repository, NullLogger<RecipeService>.Instance), new DailySimulationSectionService(repository), new NutritionalTargetService(context, TimeProvider.System, NullLogger<NutritionalTargetService>.Instance), TimeProvider.System, NullLogger<DiaryService>.Instance);
    }

    [Fact]
    public async Task AddDiaryEntry_RepeatedWithSameId_ReportsCreatedOnlyTheFirstTimeAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var userId = await SeedUserAsync(context);
        var service = NewDiaryService(context);
        var request = new DiaryEntryRequest(Guid.NewGuid(), DateTimeOffset.UtcNow, null, "Pizza", 220m, null);

        var first = await service.AddEntryAsync(request, userId, FoodDiarySource.Web, CancellationToken.None);
        var second = await service.AddEntryAsync(request, userId, FoodDiarySource.Web, CancellationToken.None);

        Assert.True(first.Created);
        Assert.False(second.Created);
        Assert.Equal(first.Id, second.Id);
    }

    private sealed record SimulationSeed(Guid SimulationId, Guid SectionId, Guid FoodId);

    private static async Task<SimulationSeed> SeedSimulationAsync(DrNutrizioNinoContext context)
    {
        var userId = await SeedUserAsync(context);
        var unitId = Constants.GetDefaultUnitOfMeasure();
        var nutrientId = Guid.NewGuid();
        var foodId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var simulationId = Guid.NewGuid();
        context.UnitsOfMeasures!.Add(new UnitOfMeasure { Id = unitId, Name = "grammo", Abbreviation = "g" });
        context.Nutrients!.Add(new Nutrient { Id = nutrientId, Name = "Energia test", DefaultUnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = foodId, Name = "Impasto", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = foodId, NutrientId = nutrientId, UnitOfMeasureId = unitId, Quantity = 200 });
        context.DailySimulationSections!.Add(new DailySimulationSection { Id = sectionId, Name = "Pranzo", DisplayOrder = 1 });
        context.DailySimulations!.Add(new DailySimulation { Id = simulationId, UserId = userId, Name = "Test", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return new SimulationSeed(simulationId, sectionId, foodId);
    }

    private static async Task<decimal> ReadNutrientAsync(DrNutrizioNinoContext context, Guid entryId)
    {
        context.ChangeTracker.Clear();
        return await context.DailySimulationEntryNutrients!.Where(n => n.EntryId == entryId).Select(n => n.Quantity).SingleAsync();
    }

    private static async Task<Guid> AddFoodEntryAsync(DailySimulationService service, SimulationSeed seed)
    {
        var (entryId, error) = await service.AddEntryAsync(
            seed.SimulationId,
            new AddSimulationEntryDto(seed.SectionId, (byte)DailySimulationSourceType.Food, seed.FoodId, 100m));
        Assert.Null(error);
        return entryId!.Value;
    }

    [Fact]
    public async Task UpdateQuantity_AfterFoodChange_ScalesTheCopyNotTheFoodAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedSimulationAsync(context);
        var service = new DailySimulationService(new DrRepository(context));
        var entryId = await AddFoodEntryAsync(service, seed);
        Assert.Equal(200m, await ReadNutrientAsync(context, entryId));

        // L'alimento viene corretto da 200 a 300 per 100 g: la copia già inserita non deve seguirlo
        await context.FoodsNutrients!.Where(n => n.FoodId == seed.FoodId).ExecuteUpdateAsync(s => s.SetProperty(n => n.Quantity, 300m));
        context.ChangeTracker.Clear();

        var (found, error) = await service.UpdateEntryQuantityAsync(seed.SimulationId, entryId, 150m);

        Assert.True(found);
        Assert.Null(error);
        Assert.Equal(300m, await ReadNutrientAsync(context, entryId));
        Assert.Equal(150m, (await context.DailySimulationEntries!.AsNoTracking().SingleAsync(e => e.Id == entryId)).QuantityGrams);
    }

    [Fact]
    public async Task UpdateQuantity_WithDeletedSource_StillScalesTheCopyAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedSimulationAsync(context);
        var service = new DailySimulationService(new DrRepository(context));
        var entryId = await AddFoodEntryAsync(service, seed);

        // Sorgente eliminata: SourceId nullo (come dopo la cancellazione dell'alimento)
        await context.DailySimulationEntries!.Where(e => e.Id == entryId).ExecuteUpdateAsync(s => s.SetProperty(e => e.SourceId, (Guid?)null));
        context.ChangeTracker.Clear();

        var (found, error) = await service.UpdateEntryQuantityAsync(seed.SimulationId, entryId, 50m);

        Assert.True(found);
        Assert.Null(error);
        Assert.Equal(100m, await ReadNutrientAsync(context, entryId));
    }

    [Fact]
    public async Task UpdateQuantity_WithNonPositiveOldQuantity_ReturnsErrorAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedSimulationAsync(context);
        var service = new DailySimulationService(new DrRepository(context));
        var entryId = await AddFoodEntryAsync(service, seed);
        await context.DailySimulationEntries!.Where(e => e.Id == entryId).ExecuteUpdateAsync(s => s.SetProperty(e => e.QuantityGrams, 0m));
        context.ChangeTracker.Clear();

        var (found, error) = await service.UpdateEntryQuantityAsync(seed.SimulationId, entryId, 50m);

        Assert.True(found);
        Assert.NotNull(error);
    }
}
