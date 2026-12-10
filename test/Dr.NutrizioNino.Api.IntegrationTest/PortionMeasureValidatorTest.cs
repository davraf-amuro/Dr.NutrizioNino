using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>Validatori delle misure e dei campi misura/ricetta del diario (senza database).</summary>
[Trait("Category", "Unit")]
public class PortionMeasureValidatorTest
{
    private static readonly DateTimeOffset _now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private readonly PortionMeasureRequestValidator _measure = new();
    private readonly DiaryEntryRequestValidator _entry = new(new FixedTimeProvider(_now));
    private readonly DiaryEntryUpdateRequestValidator _update = new(new FixedTimeProvider(_now));
    private readonly SyncDiaryChangeValidator _sync = new(new FixedTimeProvider(_now));

    [Theory]
    [InlineData("cucchiaio", 20, 0, true)]
    [InlineData("  misurino  ", 0.5, 3, true)]
    [InlineData("x", 5000, 0, true)]
    [InlineData("", 20, 0, false)]
    [InlineData("   ", 20, 0, false)]
    [InlineData("cucchiaio", 0, 0, false)]
    [InlineData("cucchiaio", -1, 0, false)]
    [InlineData("cucchiaio", 5000.01, 0, false)]
    [InlineData("cucchiaio", 20, -1, false)]
    public void Measure_Validates(string name, double grams, int order, bool valid) =>
        Assert.Equal(valid, _measure.Validate(new PortionMeasureRequest(name, (decimal)grams, order)).IsValid);

    [Fact]
    public void Measure_NameLongerThan50_IsInvalid() =>
        Assert.False(_measure.Validate(new PortionMeasureRequest(new string('a', 51), 10m)).IsValid);

    [Fact]
    public void Entry_WithMeasure_DoesNotNeedGrams()
    {
        var request = new DiaryEntryRequest(null, _now, Guid.NewGuid(), null, null, null, MeasureId: Guid.NewGuid(), MeasureQuantity: 2m);

        Assert.True(_entry.Validate(request).IsValid);
    }

    [Fact]
    public void Entry_WithoutMeasureAndGrams_IsInvalid() =>
        Assert.Contains("grams", _entry.Validate(new DiaryEntryRequest(null, _now, Guid.NewGuid(), null, null, null)).Errors.Keys);

    [Fact]
    public void Entry_WithRecipe_IsValidAndRecipeAndFoodAreExclusive()
    {
        Assert.True(_entry.Validate(new DiaryEntryRequest(null, _now, null, null, 100m, null, RecipeId: Guid.NewGuid())).IsValid);
        Assert.Contains("recipeId", _entry.Validate(new DiaryEntryRequest(null, _now, Guid.NewGuid(), null, 100m, null, RecipeId: Guid.NewGuid())).Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100.5)]
    public void Entry_MeasureQuantityOutOfRange_IsInvalid(double quantity) =>
        Assert.Contains("measureQuantity", _entry.Validate(
            new DiaryEntryRequest(null, _now, Guid.NewGuid(), null, null, null, MeasureId: Guid.NewGuid(), MeasureQuantity: (decimal)quantity)).Errors.Keys);

    [Fact]
    public void Entry_MeasureQuantityWithoutMeasureId_IsInvalid() =>
        Assert.Contains("measureId", _entry.Validate(
            new DiaryEntryRequest(null, _now, Guid.NewGuid(), null, 100m, null, MeasureQuantity: 2m)).Errors.Keys);

    [Fact]
    public void Entry_MeasureWithoutSource_IsInvalid() =>
        Assert.Contains("measureId", _entry.Validate(
            new DiaryEntryRequest(null, _now, null, "Pizza", null, null, MeasureId: Guid.NewGuid(), MeasureQuantity: 1m)).Errors.Keys);

    [Fact]
    public void Update_MeasureQuantityAlone_IsValid() =>
        Assert.True(_update.Validate(new DiaryEntryUpdateRequest(null, null, null, null, null, MeasureQuantity: 3m)).IsValid);

    [Fact]
    public void Update_FoodAndRecipe_AreExclusive() =>
        Assert.Contains("recipeId", _update.Validate(new DiaryEntryUpdateRequest(Guid.NewGuid(), null, null, null, null, RecipeId: Guid.NewGuid())).Errors.Keys);

    [Fact]
    public void Sync_RecipeOnly_AndOldAppWithNameOnly_AreValid()
    {
        var recipe = new SyncDiaryChange(Guid.NewGuid(), _now, null, null, null, 100m, false, _now.UtcDateTime, RecipeId: Guid.NewGuid());
        var oldApp = new SyncDiaryChange(Guid.NewGuid(), _now, null, null, "Pizza", 100m, false, _now.UtcDateTime);

        Assert.True(_sync.Validate(recipe).IsValid);
        Assert.True(_sync.Validate(oldApp).IsValid);
    }

    [Fact]
    public void Sync_WithMeasure_IgnoresGramsButChecksQuantity()
    {
        var ok = new SyncDiaryChange(Guid.NewGuid(), _now, null, Guid.NewGuid(), null, 0m, false, _now.UtcDateTime, MeasureId: Guid.NewGuid(), MeasureQuantity: 2m);
        var bad = ok with { MeasureQuantity = 0m };

        Assert.True(_sync.Validate(ok).IsValid);
        Assert.False(_sync.Validate(bad).IsValid);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
