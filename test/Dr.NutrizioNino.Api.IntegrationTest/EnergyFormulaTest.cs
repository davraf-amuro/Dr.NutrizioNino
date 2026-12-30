using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Dr.NutrizioNino.Models.Dto.Auth;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>Formule della scheda energetica, previsione, range dell'obiettivo e validatori del profilo (senza database).</summary>
[Trait("Category", "Unit")]
public class EnergyFormulaTest
{
    private const decimal Moderate = 1.375m;
    private static readonly DateTimeOffset _now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly _today = new(2026, 12, 30);

    [Fact]
    public void Compute_ReferenceCase()
    {
        var result = EnergyFormula.Compute(85m, 80m, 179m, 40, "M", Moderate, 20);

        Assert.Equal(1773.75m, EnergyFormula.Bmr(85m, 179m, 40, "M"));
        Assert.Equal(2438.9m, result.TdeeKcal);
        Assert.Equal(1951.1m, result.Kcal);
        Assert.Equal(160m, result.ProteinG);
        Assert.Equal(64m, result.FatG);
        Assert.Equal(29.3m, result.FiberG);
        Assert.Equal(169.1m, result.CarbsG);
    }

    [Fact]
    public void Bmr_Female_UsesItsOffset() =>
        Assert.Equal(10m * 60 + 6.25m * 165 - 5m * 30 - 161m, EnergyFormula.Bmr(60m, 165m, 30, "F"));

    [Theory]
    [InlineData(80, 80)]
    [InlineData(78, 80)]
    [InlineData(70, 50)] // 50 kg a 179 cm: BMI 15,6
    public void Compute_WithoutDeficit_WhenIdealIsReachedOrUnderweight(int weight, int ideal)
    {
        var result = EnergyFormula.Compute(weight, ideal, 179m, 40, "M", Moderate, 20);

        Assert.Equal(0, result.DeficitPct);
        Assert.Equal(result.TdeeKcal, result.Kcal);
    }

    [Fact]
    public void Compute_FiberNeverBelowMinimum() =>
        Assert.Equal(25m, EnergyFormula.Compute(50m, 48m, 155m, 60, "F", 1.2m, 20).FiberG);

    [Theory]
    [InlineData(2008, 12, 30, 18)]
    [InlineData(2008, 12, 31, 17)]
    [InlineData(1986, 1, 1, 40)]
    public void AgeYears_CountsCompletedYears(int year, int month, int day, int expected) =>
        Assert.Equal(expected, EnergyFormula.AgeYears(new DateOnly(year, month, day), _today));

    [Fact]
    public void Forecast_IsAWindow()
    {
        // 5 kg × 7700 / 500 = 77 giorni; +30% = 100,1 → 101
        var window = WeightForecast.Estimate(85m, 80m, 2500m, 2000m, _today);

        Assert.Equal((_today.AddDays(77), _today.AddDays(101)), window);
    }

    [Theory]
    [InlineData(80, 80, 2000)]
    [InlineData(85, 80, 2500)]
    public void Forecast_IsNull_InMaintenance(int weight, int ideal, int kcal) =>
        Assert.Null(WeightForecast.Estimate(weight, ideal, 2500m, kcal, _today));

    [Fact]
    public void Ranges_ReferenceCase()
    {
        var ranges = TargetRangeCalculator.Calculate(2000m, 170m, 160m, 30m, 64m, 80m);

        Assert.Equal(new TargetRangeDto(1800m, 2200m), ranges.Kcal);
        Assert.Equal(new TargetRangeDto(136m, 204m), ranges.Carbs);
        Assert.Equal(new TargetRangeDto(128m, 176m), ranges.Protein);
        Assert.Equal(new TargetRangeDto(30m, null), ranges.Fiber);
        Assert.Equal(new TargetRangeDto(44.4m, 77.8m), ranges.Fat);
    }

    [Fact]
    public void Ranges_FallBackAroundTheTarget_WhenReferenceDoesNotApply()
    {
        // Proteine senza peso ideale, grassi manuali oltre il 35% delle kcal
        var ranges = TargetRangeCalculator.Calculate(2000m, null, 100m, null, 100m, null);

        Assert.Null(ranges.Carbs);
        Assert.Null(ranges.Fiber);
        Assert.Equal(new TargetRangeDto(80m, 120m), ranges.Protein);
        Assert.Equal(new TargetRangeDto(80m, 120m), ranges.Fat);
    }

    [Theory]
    [InlineData(1, 1, 1, false)]
    [InlineData(2027, 1, 1, false)]
    [InlineData(2008, 12, 31, false)]
    [InlineData(2008, 12, 30, true)]
    [InlineData(1900, 1, 1, false)]
    public void Birthdate_Validates(int year, int month, int day, bool valid) =>
        Assert.Equal(valid, new UpdateBirthdateRequestValidator(new FixedTimeProvider(_now))
            .Validate(new UpdateBirthdateRequest(new DateOnly(year, month, day))).IsValid);

    [Theory]
    [InlineData(null, false)]
    [InlineData(0.0, false)]
    [InlineData(85.4, true)]
    [InlineData(854.0, false)]
    public void Weight_Validates(double? weight, bool valid) =>
        Assert.Equal(valid, new AddWeightRequestValidator().Validate(new AddWeightRequest((decimal?)weight)).IsValid);

    [Theory]
    [InlineData("slow", true)]
    [InlineData("fast", true)]
    [InlineData("extreme", false)]
    [InlineData(null, false)]
    public void Pace_Validates(string? pace, bool valid) =>
        Assert.Equal(valid, new SetEnergyPaceRequestValidator().Validate(new SetEnergyPaceRequest(pace)).IsValid);
}
