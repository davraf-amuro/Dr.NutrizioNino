using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Diario con ricette, misure e snapshot dei nutrienti, e misure di alimenti e ricette, su SQL Server reale: database
/// temporaneo creato da EnsureCreated ed eliminato a fine test. Senza SQL Server locale i test escono verdi e scrivono
/// il motivo nell'output. Non tocca il database applicativo.
/// </summary>
public sealed class DiarySnapshotDatabaseTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";

    private readonly string _databaseName = $"DrNutrizioNino_DiarySnapshotTest_{Guid.NewGuid():N}";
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

    private sealed record Seed(Guid UserId, Guid KcalId, Guid ProteinId, Guid FoodId, Guid RecipeId);

    // Impasto: 200 kcal e 10 g di proteine per 100 g. Ricetta "Pizza": 250 g di impasto + 100 g di mozzarella (250 kcal / 100 g),
    // peso cotto 300 g: 750 kcal in totale, quindi 250 kcal ogni 100 g di piatto.
    private static async Task<Seed> SeedAsync(DrNutrizioNinoContext context)
    {
        var unitId = Constants.GetDefaultUnitOfMeasure();
        var userId = Guid.NewGuid();
        var kcalId = Guid.NewGuid();
        var proteinId = Guid.NewGuid();
        var doughId = Guid.NewGuid();
        var cheeseId = Guid.NewGuid();
        context.Users.Add(new ApplicationUser { Id = userId, UserName = $"u{userId:N}", NormalizedUserName = $"U{userId:N}", Email = $"u{userId:N}@example.test" });
        context.UnitsOfMeasures!.Add(new UnitOfMeasure { Id = unitId, Name = "grammo", Abbreviation = "g" });
        context.Nutrients!.Add(new Nutrient { Id = kcalId, Name = FoodDraftCalculator.NutrientNames.Energy, DefaultUnitOfMeasureId = unitId });
        context.Nutrients!.Add(new Nutrient { Id = proteinId, Name = "Proteine", DefaultUnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = doughId, Name = "Impasto", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.Foods!.Add(new Food { Id = cheeseId, Name = "Mozzarella", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = doughId, NutrientId = kcalId, UnitOfMeasureId = unitId, Quantity = 200 });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = doughId, NutrientId = proteinId, UnitOfMeasureId = unitId, Quantity = 10 });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = cheeseId, NutrientId = kcalId, UnitOfMeasureId = unitId, Quantity = 250 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var recipes = new RecipeService(new DrRepository(context), NullLogger<RecipeService>.Instance);
        var (detail, error) = await recipes.CreateRecipeAsync(
            new CreateRecipeDto("Pizza", [new(doughId, 250m), new(cheeseId, 100m)], 300m));
        Assert.Null(error);
        context.ChangeTracker.Clear();
        return new Seed(userId, kcalId, proteinId, doughId, detail!.Id);
    }

    private static DiaryService NewDiary(DrNutrizioNinoContext context)
    {
        var repository = new DrRepository(context);
        return new DiaryService(
            repository,
            new RecipeService(repository, NullLogger<RecipeService>.Instance),
            new DailySimulationSectionService(repository),
            new NutritionalTargetService(context, TimeProvider.System, NullLogger<NutritionalTargetService>.Instance),
            TimeProvider.System,
            NullLogger<DiaryService>.Instance);
    }

    private static SyncService NewSync(DrNutrizioNinoContext context)
    {
        var repository = new DrRepository(context);
        return new SyncService(
            repository,
            NewDiary(context),
            new DailySimulationSectionService(repository),
            new RecipeService(repository, NullLogger<RecipeService>.Instance),
            new SyncDiaryChangeValidator(TimeProvider.System),
            new SyncRecipeCreateValidator(),
            TimeProvider.System,
            NullLogger<SyncService>.Instance);
    }

    private static PortionMeasureService NewMeasures(DrNutrizioNinoContext context) =>
        new(new DrRepository(context), TimeProvider.System, NullLogger<PortionMeasureService>.Instance);

    private static async Task<Guid> AddMeasureAsync(DrNutrizioNinoContext context, Seed seed, Guid? foodId, Guid? recipeId, string name, decimal grams)
    {
        var result = foodId is { } f
            ? await NewMeasures(context).CreateForFoodAsync(f, new PortionMeasureRequest(name, grams), seed.UserId, CancellationToken.None)
            : await NewMeasures(context).CreateForRecipeAsync(recipeId!.Value, new PortionMeasureRequest(name, grams), seed.UserId, CancellationToken.None);
        Assert.Equal(PortionMeasureStatus.Ok, result.Status);
        context.ChangeTracker.Clear();
        return result.Measure!.Id;
    }

    private static DiaryEntryRequest Request(Guid? foodId, Guid? recipeId, decimal? grams, Guid? measureId = null, decimal? measureQuantity = null, string? name = null) =>
        new(Guid.NewGuid(), DateTimeOffset.UtcNow, foodId, name, grams, null, recipeId, measureId, measureQuantity);

    private static async Task<IReadOnlyDictionary<string, decimal>> SnapshotAsync(DrNutrizioNinoContext context, Guid entryId)
    {
        context.ChangeTracker.Clear();
        return await context.DiaryEntryNutrients!.IgnoreQueryFilters()
            .Where(n => n.EntryId == entryId)
            .Select(n => new { n.Nutrient.Name, n.Quantity })
            .ToDictionaryAsync(n => n.Name, n => n.Quantity);
    }

    private static async Task<FoodDiaryEntry> LoadEntryAsync(DrNutrizioNinoContext context, Guid entryId)
    {
        context.ChangeTracker.Clear();
        return await context.FoodDiaryEntries!.IgnoreQueryFilters().AsNoTracking().SingleAsync(e => e.Id == entryId);
    }

    [Fact]
    public async Task AddEntry_FromFood_SavesSnapshotAndKcalFromItAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var diary = NewDiary(context);

        var request = Request(seed.FoodId, null, 150m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);

        var snapshot = await SnapshotAsync(context, request.Id!.Value);
        Assert.Equal(300m, snapshot[FoodDraftCalculator.NutrientNames.Energy]);
        Assert.Equal(15m, snapshot["Proteine"]);
        Assert.NotNull((await LoadEntryAsync(context, request.Id.Value)).NutrientsSnapshotAt);

        var day = await diary.GetDayAsync(seed.UserId, DateOnly.FromDateTime(request.EatenAt.DateTime), CancellationToken.None);
        Assert.Equal(300m, Assert.Single(day).Kcal);
    }

    [Fact]
    public async Task AddEntry_FromRecipeWithCookedWeight_ScalesOnEffectiveWeightAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var diary = NewDiary(context);

        // 750 kcal totali su 300 g cotti: 150 g = 375 kcal
        var request = Request(null, seed.RecipeId, 150m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);

        var entry = await LoadEntryAsync(context, request.Id!.Value);
        Assert.Equal(seed.RecipeId, entry.RecipeId);
        Assert.Null(entry.FoodId);
        Assert.Equal("Pizza", entry.FoodName);
        Assert.Equal(375m, (await SnapshotAsync(context, entry.Id))[FoodDraftCalculator.NutrientNames.Energy]);
    }

    [Fact]
    public async Task AddEntry_WithMeasure_ComputesGramsOnServerAndCopiesLabelAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var measureId = await AddMeasureAsync(context, seed, seed.FoodId, null, "cucchiaio", 20m);
        var diary = NewDiary(context);

        // I grammi inviati (999) sono ignorati: 2 x 20 g = 40 g
        var request = Request(seed.FoodId, null, 999m, measureId, 2m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);

        var entry = await LoadEntryAsync(context, request.Id!.Value);
        Assert.Equal(40m, entry.Grams);
        Assert.Equal(measureId, entry.MeasureId);
        Assert.Equal(2m, entry.MeasureQuantity);
        Assert.Equal("cucchiaio", entry.MeasureLabel);
        Assert.Equal(80m, (await SnapshotAsync(context, entry.Id))[FoodDraftCalculator.NutrientNames.Energy]);
    }

    [Fact]
    public async Task AddEntry_WithMeasureOfAnotherItem_IsRejectedAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var recipeMeasure = await AddMeasureAsync(context, seed, null, seed.RecipeId, "fetta", 120m);
        var diary = NewDiary(context);

        await Assert.ThrowsAsync<DiaryException>(() => diary.AddEntryAsync(
            Request(seed.FoodId, null, null, recipeMeasure, 1m), seed.UserId, FoodDiarySource.Web, CancellationToken.None));
    }

    [Fact]
    public async Task Snapshot_StaysStable_WhenFoodChangesAfterwardsAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var diary = NewDiary(context);
        var request = Request(seed.FoodId, null, 100m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);

        // L'alimento viene corretto da 200 a 300 kcal per 100 g: la voce già registrata non lo segue
        await context.FoodsNutrients!.Where(n => n.FoodId == seed.FoodId && n.NutrientId == seed.KcalId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Quantity, 300m));
        context.ChangeTracker.Clear();
        Assert.Equal(200m, (await SnapshotAsync(context, request.Id!.Value))[FoodDraftCalculator.NutrientNames.Energy]);

        // Cambiare solo l'orario non ricalcola; cambiare i grammi è una nuova registrazione dalla sorgente corrente
        await diary.UpdateEntryAsync(request.Id.Value, new DiaryEntryUpdateRequest(null, null, null, null, DateTimeOffset.UtcNow.AddMinutes(-5)), seed.UserId, CancellationToken.None);
        Assert.Equal(200m, (await SnapshotAsync(context, request.Id.Value))[FoodDraftCalculator.NutrientNames.Energy]);

        await diary.UpdateEntryAsync(request.Id.Value, new DiaryEntryUpdateRequest(null, null, 50m, null, null), seed.UserId, CancellationToken.None);
        Assert.Equal(150m, (await SnapshotAsync(context, request.Id.Value))[FoodDraftCalculator.NutrientNames.Energy]);
    }

    [Fact]
    public async Task Provisional_HasNoSnapshot_UntilReconciledAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var diary = NewDiary(context);
        var request = Request(null, null, 100m, name: "Pizza fuori casa");
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);

        Assert.Empty(await SnapshotAsync(context, request.Id!.Value));
        Assert.Null((await LoadEntryAsync(context, request.Id.Value)).NutrientsSnapshotAt);
        Assert.Single(await diary.GetUnresolvedAsync(seed.UserId, CancellationToken.None));

        var reconciled = await diary.UpdateEntryAsync(request.Id.Value, new DiaryEntryUpdateRequest(null, null, null, null, null, RecipeId: seed.RecipeId), seed.UserId, CancellationToken.None);

        Assert.Equal("Pizza", reconciled!.FoodName);
        Assert.Equal(seed.RecipeId, reconciled.RecipeId);
        Assert.Equal(250m, reconciled.Kcal);
        Assert.Equal(250m, (await SnapshotAsync(context, request.Id.Value))[FoodDraftCalculator.NutrientNames.Energy]);
        Assert.Empty(await diary.GetUnresolvedAsync(seed.UserId, CancellationToken.None));
    }

    [Fact]
    public async Task Recipe_StaleIsRecalculatedBeforeTheSnapshotAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var diary = NewDiary(context);

        // Impasto da 200 a 300 kcal per 100 g: la ricetta passa da 750 a 1000 kcal totali
        await context.FoodsNutrients!.Where(n => n.FoodId == seed.FoodId && n.NutrientId == seed.KcalId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Quantity, 300m));
        await new DrRepository(context).MarkRecipesStaleByFoodIdAsync(seed.FoodId);
        context.ChangeTracker.Clear();

        var request = Request(null, seed.RecipeId, 300m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);

        // 250 g x 3 + 100 g x 2,5 = 1000 kcal sul peso cotto di 300 g
        Assert.Equal(1000m, (await SnapshotAsync(context, request.Id!.Value))[FoodDraftCalculator.NutrientNames.Energy]);
    }

    [Fact]
    public async Task SyncPush_OldAppOnRecipeEntry_KeepsRecipeAndMeasureAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var measureId = await AddMeasureAsync(context, seed, null, seed.RecipeId, "fetta", 100m);
        var diary = NewDiary(context);
        var sync = NewSync(context);
        var request = Request(null, seed.RecipeId, null, measureId, 2m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);
        var entryId = request.Id!.Value;

        // L'app vecchia vede la voce come provvisoria ("Pizza", nessun foodId) e la rimanda cambiando solo l'orario
        var sameGrams = new SyncDiaryChange(entryId, DateTimeOffset.UtcNow.AddMinutes(-3), null, null, "Pizza", 200m, false, DateTime.UtcNow.AddMinutes(1));
        var result = await sync.PushDiaryAsync(seed.UserId, new SyncDiaryPushRequest([sameGrams]), CancellationToken.None);
        Assert.Equal(SyncItemStatus.Updated, Assert.Single(result.Results).Status);

        var kept = await LoadEntryAsync(context, entryId);
        Assert.Equal(seed.RecipeId, kept.RecipeId);
        Assert.Null(kept.FoodId);
        Assert.Equal("Pizza", kept.FoodName);
        Assert.Equal(measureId, kept.MeasureId);
        Assert.Equal("fetta", kept.MeasureLabel);
        Assert.Equal(500m, (await SnapshotAsync(context, entryId))[FoodDraftCalculator.NutrientNames.Energy]);

        // Cambia i grammi: la ricetta resta, la misura non descrive più la voce, lo snapshot segue i nuovi grammi
        var otherGrams = sameGrams with { Grams = 100m, ModifiedAt = DateTime.UtcNow.AddMinutes(2) };
        await sync.PushDiaryAsync(seed.UserId, new SyncDiaryPushRequest([otherGrams]), CancellationToken.None);

        var changed = await LoadEntryAsync(context, entryId);
        Assert.Equal(seed.RecipeId, changed.RecipeId);
        Assert.Equal(100m, changed.Grams);
        Assert.Null(changed.MeasureId);
        Assert.Null(changed.MeasureLabel);
        Assert.Equal(250m, (await SnapshotAsync(context, entryId))[FoodDraftCalculator.NutrientNames.Energy]);

        // Il pull espone ricetta, etichetta misura e kcal dallo snapshot
        var page = await sync.GetDiaryAsync(seed.UserId, null, 0, null, CancellationToken.None);
        var pulled = Assert.Single(page.Items);
        Assert.Equal(seed.RecipeId, pulled.RecipeId);
        Assert.Equal(250m, pulled.Kcal);
    }

    [Fact]
    public async Task SyncPush_NewEntry_ComputesSnapshotOnServerAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var measureId = await AddMeasureAsync(context, seed, seed.FoodId, null, "misurino", 30m);
        var sync = NewSync(context);
        var id = Guid.NewGuid();

        var change = new SyncDiaryChange(id, DateTimeOffset.UtcNow, null, seed.FoodId, null, 1m, false, DateTime.UtcNow, MeasureId: measureId, MeasureQuantity: 2m);
        var result = await sync.PushDiaryAsync(seed.UserId, new SyncDiaryPushRequest([change]), CancellationToken.None);

        Assert.Equal(SyncItemStatus.Created, Assert.Single(result.Results).Status);
        var entry = await LoadEntryAsync(context, id);
        Assert.Equal(60m, entry.Grams);
        Assert.Equal("misurino", entry.MeasureLabel);
        Assert.Equal(120m, (await SnapshotAsync(context, id))[FoodDraftCalculator.NutrientNames.Energy]);
    }

    [Fact]
    public async Task Measures_Authorization_DuplicatesAndDeleteAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var otherUser = Guid.NewGuid();
        var privateFood = Guid.NewGuid();
        context.Users.Add(new ApplicationUser { Id = otherUser, UserName = $"u{otherUser:N}", NormalizedUserName = $"U{otherUser:N}", Email = $"u{otherUser:N}@example.test" });
        context.Foods!.Add(new Food { Id = privateFood, Name = "Mio", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = Constants.GetDefaultUnitOfMeasure(), OwnerId = otherUser });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var measures = NewMeasures(context);
        var request = new PortionMeasureRequest("cucchiaio", 20m);

        // Alimento di un altro utente: vietato; alimento di catalogo (senza proprietario): consentito a chiunque
        Assert.Equal(PortionMeasureStatus.Forbidden, (await measures.CreateForFoodAsync(privateFood, request, seed.UserId, default)).Status);
        var created = await measures.CreateForFoodAsync(seed.FoodId, request, seed.UserId, default);
        Assert.Equal(PortionMeasureStatus.Ok, created.Status);
        Assert.Equal(PortionMeasureStatus.NotFound, (await measures.CreateForFoodAsync(Guid.NewGuid(), request, seed.UserId, default)).Status);

        // Nome unico per sorgente, ma lo stesso nome vale su un'altra
        Assert.Equal(PortionMeasureStatus.DuplicateName, (await measures.CreateForFoodAsync(seed.FoodId, request with { Grams = 25m }, otherUser, default)).Status);
        Assert.Equal(PortionMeasureStatus.Ok, (await measures.CreateForRecipeAsync(seed.RecipeId, request, seed.UserId, default)).Status);

        // Modifica e cancellazione rispettano la stessa regola
        var otherMeasure = await measures.CreateForFoodAsync(privateFood, request, otherUser, default);
        Assert.Equal(PortionMeasureStatus.Forbidden, (await measures.UpdateAsync(otherMeasure.Measure!.Id, request with { Grams = 30m }, seed.UserId, default)).Status);
        Assert.Equal(PortionMeasureStatus.Forbidden, (await measures.DeleteAsync(otherMeasure.Measure.Id, seed.UserId, default)).Status);
        Assert.Equal(PortionMeasureStatus.NotFound, (await measures.UpdateAsync(Guid.NewGuid(), request, seed.UserId, default)).Status);

        var updated = await measures.UpdateAsync(created.Measure!.Id, request with { Grams = 22m, DisplayOrder = 2 }, seed.UserId, default);
        Assert.Equal(22m, updated.Measure!.Grams);
        Assert.Equal(2, updated.Measure.DisplayOrder);

        var list = await measures.GetForFoodAsync(seed.FoodId, default);
        Assert.Equal("cucchiaio", Assert.Single(list!).Name);
        Assert.Null(await measures.GetForFoodAsync(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task DeleteMeasure_KeepsDiaryEntryWithLabelAndQuantityAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var measureId = await AddMeasureAsync(context, seed, seed.FoodId, null, "cucchiaio", 20m);
        var diary = NewDiary(context);
        var request = Request(seed.FoodId, null, null, measureId, 2m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);
        context.ChangeTracker.Clear();

        var deleted = await NewMeasures(context).DeleteAsync(measureId, seed.UserId, default);

        Assert.Equal(PortionMeasureStatus.Ok, deleted.Status);
        var entry = await LoadEntryAsync(context, request.Id!.Value);
        Assert.Null(entry.MeasureId);
        Assert.Equal("cucchiaio", entry.MeasureLabel);
        Assert.Equal(2m, entry.MeasureQuantity);
        Assert.Equal(40m, entry.Grams);
    }

    [Fact]
    public async Task DiaryItems_ListFoodsAndRecipesWithMeasuresAndLastUsedAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var spoon = await AddMeasureAsync(context, seed, seed.FoodId, null, "cucchiaio", 20m);
        await AddMeasureAsync(context, seed, seed.FoodId, null, "misurino", 30m);
        var slice = await AddMeasureAsync(context, seed, null, seed.RecipeId, "fetta", 120m);
        var diary = NewDiary(context);
        await diary.AddEntryAsync(Request(seed.FoodId, null, null, spoon, 1m), seed.UserId, FoodDiarySource.Web, CancellationToken.None);
        context.ChangeTracker.Clear();

        var items = await diary.GetItemsAsync(seed.UserId, CancellationToken.None);

        var food = items.Single(i => i.Type == DiaryItemType.Food && i.Id == seed.FoodId);
        Assert.Equal(2, food.Measures.Count);
        Assert.Equal(spoon, food.LastMeasureId);
        var recipe = items.Single(i => i.Type == DiaryItemType.Recipe);
        Assert.Equal(seed.RecipeId, recipe.Id);
        Assert.Equal(slice, Assert.Single(recipe.Measures).Id);
        Assert.Null(recipe.LastMeasureId);
        Assert.Equal(DiaryItemType.Food, items[0].Type);
    }

    [Fact]
    public async Task UpdateEntry_SourceDeleted_ScalesSnapshotProportionallyAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var diary = NewDiary(context);
        var request = Request(seed.FoodId, null, 100m);
        await diary.AddEntryAsync(request, seed.UserId, FoodDiarySource.Web, CancellationToken.None);
        var entryId = request.Id!.Value;
        Assert.Equal(200m, (await SnapshotAsync(context, entryId))[FoodDraftCalculator.NutrientNames.Energy]);

        // Alimento cancellato: la voce non ha più sorgente ma conserva lo snapshot
        await context.Foods!.Where(f => f.Id == seed.FoodId).ExecuteUpdateAsync(s => s.SetProperty(f => f.IsDeleted, true));
        context.ChangeTracker.Clear();

        var updated = await diary.UpdateEntryAsync(entryId, new DiaryEntryUpdateRequest(null, null, 200m, null, null), seed.UserId, CancellationToken.None);

        Assert.Equal(400m, updated!.Kcal);
        var snapshot = await SnapshotAsync(context, entryId);
        Assert.Equal(400m, snapshot[FoodDraftCalculator.NutrientNames.Energy]);
        Assert.Equal(20m, snapshot["Proteine"]);
        Assert.Equal(200m, (await LoadEntryAsync(context, entryId)).Grams);

        // Le kcal del giorno vengono dallo snapshot: coerenti con la voce
        var day = await diary.GetDayAsync(seed.UserId, DateOnly.FromDateTime(request.EatenAt.DateTime), CancellationToken.None);
        Assert.Equal(400m, Assert.Single(day).Kcal);
    }

    [Fact]
    public async Task SyncPush_InvalidMeasureWithOutOfRangeGrams_IsRejectedWithoutFailingTheBatchAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var sync = NewSync(context);
        var fakeMeasure = Guid.NewGuid();
        var bad = new SyncDiaryChange(Guid.NewGuid(), DateTimeOffset.UtcNow, null, seed.FoodId, null, 999999m, false, DateTime.UtcNow, MeasureId: fakeMeasure, MeasureQuantity: 2m);
        var good = new SyncDiaryChange(Guid.NewGuid(), DateTimeOffset.UtcNow, null, seed.FoodId, null, 50m, false, DateTime.UtcNow);
        var fallback = new SyncDiaryChange(Guid.NewGuid(), DateTimeOffset.UtcNow, null, seed.FoodId, null, 80m, false, DateTime.UtcNow, MeasureId: fakeMeasure, MeasureQuantity: 2m);

        var result = await sync.PushDiaryAsync(seed.UserId, new SyncDiaryPushRequest([bad, good, fallback]), CancellationToken.None);

        Assert.Equal(SyncItemStatus.Rejected, result.Results[0].Status);
        Assert.Equal(SyncItemStatus.Created, result.Results[1].Status);
        // Misura non valida ma grammi validi: ripiego sui grammi inviati
        Assert.Equal(SyncItemStatus.Created, result.Results[2].Status);
        Assert.Equal(80m, (await LoadEntryAsync(context, fallback.Id)).Grams);
    }

    [Fact]
    public async Task MeasureName_UniqueIndexViolation_IsReportedAsDuplicateAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddMeasureAsync(context, seed, seed.FoodId, null, "cucchiaio", 20m);

        // Race simulata: un'altra richiesta ha già inserito lo stesso nome dopo il controllo applicativo
        var repository = new DrRepository(context);
        var duplicate = new PortionMeasure { Id = Guid.NewGuid(), FoodId = seed.FoodId, Name = "cucchiaio", Grams = 25m, UpdatedAt = DateTime.UtcNow };
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => repository.AddMeasureAsync(duplicate));
        Assert.True(DrRepository.IsMeasureNameConflict(ex));
    }
}
