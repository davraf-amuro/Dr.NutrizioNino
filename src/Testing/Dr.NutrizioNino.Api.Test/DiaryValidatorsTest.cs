using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

public class DiaryValidatorsTest
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid _foodId = Guid.NewGuid();

    private readonly DiaryEntryRequestValidator _web = new(new FixedTimeProvider(_now));
    private readonly ServiceDiaryEntryRequestValidator _service = new(new FixedTimeProvider(_now));
    private readonly DiaryEntryUpdateRequestValidator _update = new(new FixedTimeProvider(_now));

    [Fact]
    public void Service_ValidEntryWithFood_IsValid() =>
        Assert.True(_service.Validate(Entry()).IsValid);

    [Fact]
    public void Service_ValidProvisionalEntry_IsValid() =>
        Assert.True(_service.Validate(Provisional("Pane del forno")).IsValid);

    [Fact]
    public void Service_MissingOrEmptyId_IsInvalid()
    {
        Assert.Contains("id", _service.Validate(Entry() with { Id = null }).Errors.Keys);
        Assert.Contains("id", _service.Validate(Entry() with { Id = Guid.Empty }).Errors.Keys);
    }

    [Fact]
    public void Web_MissingId_IsValid_ButEmptyGuidIsNot()
    {
        Assert.True(_web.Validate(Entry() with { Id = null }).IsValid);
        Assert.Contains("id", _web.Validate(Entry() with { Id = Guid.Empty }).Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(0.04)]
    [InlineData(5000.1)]
    [InlineData(100000)]
    public void Grams_OutOfRange_IsInvalid(double grams) =>
        Assert.Contains("grams", _service.Validate(Entry(grams: (decimal)grams)).Errors.Keys);

    [Theory]
    [InlineData(0.1)]
    [InlineData(80)]
    [InlineData(5000)]
    public void Grams_InRange_IsValid(double grams) =>
        Assert.True(_service.Validate(Entry(grams: (decimal)grams)).IsValid);

    [Fact]
    public void FoodIdAndFoodName_BothMissing_IsInvalid()
    {
        var result = _service.Validate(Provisional(null));
        Assert.Contains("foodName", result.Errors.Keys);

        Assert.Contains("foodName", _service.Validate(Provisional("   ")).Errors.Keys);
    }

    [Fact]
    public void FoodName_LongerThan100_IsInvalid()
    {
        Assert.Contains("foodName", _service.Validate(Provisional(new string('x', 101))).Errors.Keys);
        Assert.True(_service.Validate(Provisional(new string('x', 100))).IsValid);
    }

    [Fact]
    public void FoodName_IsOptionalWhenFoodIdIsGiven() =>
        Assert.True(_service.Validate(Entry()).IsValid);

    [Fact]
    public void EatenAt_MoreThanOneDayAhead_IsInvalid_NowAndPastAreValid()
    {
        Assert.Contains("eatenAt", _service.Validate(Entry(eatenAt: _now.AddDays(1).AddMinutes(1))).Errors.Keys);
        Assert.True(_service.Validate(Entry(eatenAt: _now.AddDays(1))).IsValid);
        Assert.True(_service.Validate(Entry(eatenAt: _now.AddDays(-30))).IsValid);
    }

    [Fact]
    public void EatenAt_Default_IsInvalid() =>
        Assert.Contains("eatenAt", _service.Validate(Entry() with { EatenAt = default }).Errors.Keys);

    [Fact]
    public void EatenAt_WithOffset_IsComparedAsAnInstant()
    {
        // 14:30 a +02:00 sono le 12:30 UTC: non oltre un giorno avanti.
        var local = new DateTimeOffset(2026, 12, 1, 14, 30, 0, TimeSpan.FromHours(2));
        Assert.True(_service.Validate(Entry(eatenAt: local)).IsValid);
    }

    [Fact]
    public void EmptySectionGuid_IsInvalid() =>
        Assert.Contains("sectionId", _service.Validate(Entry() with { SectionId = Guid.Empty }).Errors.Keys);

    [Fact]
    public void Update_EmptyBody_IsValid_BecauseEveryFieldIsOptional() =>
        Assert.True(_update.Validate(new DiaryEntryUpdateRequest(null, null, null, null, null)).IsValid);

    [Fact]
    public void Update_ValidReconciliation_IsValid() =>
        Assert.True(_update.Validate(new DiaryEntryUpdateRequest(_foodId, null, 120m, Guid.NewGuid(), _now)).IsValid);

    [Fact]
    public void Update_InvalidFields_AreReported()
    {
        var result = _update.Validate(new DiaryEntryUpdateRequest(Guid.Empty, "  ", 0m, Guid.Empty, _now.AddDays(3)));

        Assert.Equivalent(new[] { "foodId", "foodName", "grams", "sectionId", "eatenAt" }, result.Errors.Keys);
    }

    [Theory]
    [InlineData(0, "Colazione")]
    [InlineData(10, "Colazione")]
    [InlineData(11, "Pranzo")]
    [InlineData(14, "Pranzo")]
    [InlineData(15, "Spuntino")]
    [InlineData(17, "Spuntino")]
    [InlineData(18, "Cena")]
    [InlineData(23, "Cena")]
    public void SectionName_FollowsTheLocalHour(int hour, string expected) =>
        Assert.Equal(expected, DiarySectionNames.ForHour(hour));

    // Voce con alimento del catalogo.
    private static DiaryEntryRequest Entry(
        Guid? id = null,
        DateTimeOffset? eatenAt = null,
        decimal grams = 80m,
        Guid? sectionId = null) =>
        new(id ?? Guid.NewGuid(), eatenAt ?? _now.AddHours(-1), _foodId, null, grams, sectionId);

    // Voce provvisoria: solo testo libero.
    private static DiaryEntryRequest Provisional(string? foodName) =>
        new(Guid.NewGuid(), _now.AddHours(-1), null, foodName, 80m, null);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
