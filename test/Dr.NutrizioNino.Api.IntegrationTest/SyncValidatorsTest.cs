using Dr.NutrizioNino.Api.DeviceAuth;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

[Trait("Category", "Unit")]
public class SyncValidatorsTest
{
    private static readonly DateTimeOffset _now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid _foodId = Guid.NewGuid();

    private readonly SyncDiaryChangeValidator _change = new(new FixedTimeProvider(_now));
    private readonly SyncDiaryPushRequestValidator _diaryBatch = new();
    private readonly SyncRecipeCreateValidator _recipe = new();
    private readonly SyncRecipePushRequestValidator _recipeBatch = new();
    private readonly SyncPullQueryValidator _pull = new();
    private readonly CreateDeviceTokenRequestValidator _deviceName = new();

    [Fact]
    public void DiaryChange_WithFood_IsValid() => Assert.True(_change.Validate(Change()).IsValid);

    [Fact]
    public void DiaryChange_ProvisionalWithName_IsValid() =>
        Assert.True(_change.Validate(Provisional("Pane del forno")).IsValid);

    [Fact]
    public void DiaryChange_ProvisionalWithoutName_IsInvalid()
    {
        Assert.Contains("foodName", _change.Validate(Provisional(null)).Errors.Keys);
        Assert.Contains("foodName", _change.Validate(Provisional("   ")).Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(0.04)]
    [InlineData(5000.1)]
    public void DiaryChange_GramsOutOfRange_IsInvalid(double grams) =>
        Assert.Contains("grams", _change.Validate(Change((decimal)grams)).Errors.Keys);

    [Fact]
    public void DiaryChange_FoodNameTooLong_IsInvalid() =>
        Assert.Contains("foodName", _change.Validate(Provisional(new string('a', SyncLimits.DiaryFoodNameMaxLength + 1))).Errors.Keys);

    [Fact]
    public void DiaryChange_EmptyIdsAndDefaultDates_AreInvalid()
    {
        var errors = _change.Validate(Change() with { Id = Guid.Empty, EatenAt = default, ModifiedAt = default, SectionId = Guid.Empty, FoodId = Guid.Empty }).Errors.Keys;

        Assert.Contains("id", errors);
        Assert.Contains("eatenAt", errors);
        Assert.Contains("modifiedAt", errors);
        Assert.Contains("sectionId", errors);
        Assert.Contains("foodId", errors);
    }

    [Fact]
    public void DiaryChange_EatenFarInTheFuture_IsInvalid() =>
        Assert.Contains("eatenAt", _change.Validate(Change() with { EatenAt = _now.AddDays(2) }).Errors.Keys);

    [Fact]
    public void DiaryBatch_EmptyOrNull_IsInvalid()
    {
        Assert.Contains("changes", _diaryBatch.Validate(new SyncDiaryPushRequest([])).Errors.Keys);
        Assert.Contains("changes", _diaryBatch.Validate(new SyncDiaryPushRequest(null!)).Errors.Keys);
    }

    [Fact]
    public void DiaryBatch_OverLimit_IsInvalid_AtLimitIsValid()
    {
        var atLimit = Enumerable.Range(0, SyncLimits.MaxPushBatch).Select(_ => Change()).ToList();
        Assert.True(_diaryBatch.Validate(new SyncDiaryPushRequest(atLimit)).IsValid);

        atLimit.Add(Change());
        Assert.Contains("changes", _diaryBatch.Validate(new SyncDiaryPushRequest(atLimit)).Errors.Keys);
    }

    [Fact]
    public void Recipe_Valid_IsValid() => Assert.True(_recipe.Validate(Recipe()).IsValid);

    [Fact]
    public void Recipe_NameMissingOrTooLong_IsInvalid()
    {
        Assert.Contains("name", _recipe.Validate(Recipe(name: " ")).Errors.Keys);
        Assert.Contains("name", _recipe.Validate(Recipe(name: new string('r', SyncLimits.RecipeNameMaxLength + 1))).Errors.Keys);
        Assert.True(_recipe.Validate(Recipe(name: new string('r', SyncLimits.RecipeNameMaxLength))).IsValid);
    }

    [Fact]
    public void Recipe_EmptyIngredients_IsInvalid() =>
        Assert.Contains("ingredients", _recipe.Validate(Recipe() with { Ingredients = [] }).Errors.Keys);

    [Fact]
    public void Recipe_BadIngredients_AreInvalid()
    {
        Assert.Contains("ingredients", _recipe.Validate(Recipe() with { Ingredients = [new(Guid.Empty, 10)] }).Errors.Keys);
        Assert.Contains("ingredients", _recipe.Validate(Recipe() with { Ingredients = [new(_foodId, 0)] }).Errors.Keys);
        Assert.Contains("ingredients", _recipe.Validate(Recipe() with { Ingredients = [new(_foodId, 10), new(_foodId, 20)] }).Errors.Keys);
        Assert.Contains("ingredients", _recipe.Validate(Recipe() with { Ingredients = [new(_foodId, 6000), new(Guid.NewGuid(), 6000)] }).Errors.Keys);
    }

    [Fact]
    public void RecipeBatch_EmptyAndOverLimit_AreInvalid()
    {
        Assert.Contains("recipes", _recipeBatch.Validate(new SyncRecipePushRequest([])).Errors.Keys);
        var tooMany = Enumerable.Range(0, SyncLimits.MaxPushBatch + 1).Select(_ => Recipe()).ToList();
        Assert.Contains("recipes", _recipeBatch.Validate(new SyncRecipePushRequest(tooMany)).Errors.Keys);
    }

    [Fact]
    public void Pull_SinceParsing()
    {
        Assert.True(_pull.Validate(new SyncPullQuery(null, 0)).IsValid);
        Assert.True(_pull.Validate(new SyncPullQuery("2026-12-04T10:00:00.1234567Z", 3)).IsValid);
        Assert.Equal(new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc), new SyncPullQuery("2026-12-04T11:00:00+01:00", 0).SinceUtc);
        Assert.Contains("since", _pull.Validate(new SyncPullQuery("ieri", 0)).Errors.Keys);
        Assert.Contains("page", _pull.Validate(new SyncPullQuery(null, -1)).Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DeviceName_Missing_IsInvalid(string? name) =>
        Assert.Contains("name", _deviceName.Validate(new CreateDeviceTokenRequest(name!)).Errors.Keys);

    [Fact]
    public void DeviceName_Limits()
    {
        Assert.True(_deviceName.Validate(new CreateDeviceTokenRequest("Pixel di Davide")).IsValid);
        Assert.True(_deviceName.Validate(new CreateDeviceTokenRequest(new string('d', SyncLimits.DeviceNameMaxLength))).IsValid);
        Assert.Contains("name", _deviceName.Validate(new CreateDeviceTokenRequest(new string('d', SyncLimits.DeviceNameMaxLength + 1))).Errors.Keys);
    }

    [Fact]
    public void DeviceToken_IsRandomBase64Url_AndHashIsStable()
    {
        var a = DeviceTokenHasher.GenerateToken();
        var b = DeviceTokenHasher.GenerateToken();

        Assert.NotEqual(a, b);
        Assert.Equal(43, a.Length);
        Assert.DoesNotContain('+', a);
        Assert.DoesNotContain('/', a);
        Assert.DoesNotContain('=', a);
        Assert.Equal(32, DeviceTokenHasher.Hash(a).Length);
        Assert.Equal(DeviceTokenHasher.Hash(a), DeviceTokenHasher.Hash(a));
        Assert.NotEqual(DeviceTokenHasher.Hash(a), DeviceTokenHasher.Hash(b));
    }

    private static SyncDiaryChange Change(decimal grams = 80) =>
        new(Guid.NewGuid(), _now.AddHours(-1), SectionId: null, FoodId: _foodId, FoodName: null, Grams: grams, IsDeleted: false, ModifiedAt: _now.UtcDateTime);

    private static SyncDiaryChange Provisional(string? name, decimal grams = 80) =>
        Change(grams) with { FoodId = null, FoodName = name };

    private static SyncRecipeCreate Recipe(string name = "Pasta al pomodoro") =>
        new(Guid.NewGuid(), name, [new SyncRecipeIngredientDto(_foodId, 100)]);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
