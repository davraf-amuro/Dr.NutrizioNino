using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Names = Dr.NutrizioNino.Api.Services.FoodDraftCalculator.NutrientNames;

[Trait("Category", "Unit")]
public class FoodDraftCalculatorTest
{
    private static readonly byte[] _key = [1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly Guid _grams = Guid.Parse("DCA98E63-9327-4AD7-8E01-04DDB5DDCF0E");
    private static readonly Guid _fatId = Guid.NewGuid();
    private static readonly Guid _kcalId = Guid.NewGuid();

    [Theory]
    [InlineData("g", "gr")]
    [InlineData(" G ", "gr")]
    [InlineData("µg", "mcg")]
    [InlineData("ug", "mcg")]
    [InlineData("KJ", "kJ")]
    [InlineData("mg", "mg")]
    [InlineData("kcal", "kcal")]
    public void NormalizeUnit_MapsLabelUnitsToCatalog(string label, string expected) =>
        Assert.Equal(expected, FoodDraftCalculator.NormalizeUnit(label));

    [Fact]
    public void ToPer100_ConvertsServingValues()
    {
        // 6 g di grassi su porzione da 30 g → 20 g per 100 g
        Assert.Equal(20m, FoodDraftCalculator.ToPer100(6m, NutrientBasis.PerServing, 30m));
        Assert.Equal(6m, FoodDraftCalculator.ToPer100(6m, NutrientBasis.Per100, null));
    }

    [Fact]
    public void RoundForStorage_KeepsThreeDecimals() =>
        Assert.Equal(0.333m, FoodDraftCalculator.RoundForStorage(1m / 3m));

    [Fact]
    public void CheckCoherence_ConsistentLabel_NoWarnings()
    {
        var values = new Dictionary<string, decimal>
        {
            [Names.Energy] = 410m,
            [Names.Fat] = 10m,
            [Names.SaturatedFat] = 2m,
            [Names.Carbohydrates] = 70m,
            [Names.Sugars] = 5m,
            [Names.Protein] = 10m,
            [Names.Salt] = 1m,
            [Names.Sodium] = 400m,
        };

        Assert.Empty(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams));
    }

    [Fact]
    public void CheckCoherence_KjReadAsKcal_Warns()
    {
        var values = new Dictionary<string, decimal>
        {
            [Names.Energy] = 1715m,
            [Names.Fat] = 10m,
            [Names.Carbohydrates] = 70m,
            [Names.Protein] = 10m,
        };

        Assert.Contains(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams), w => w.Code == FoodIssueCodes.EnergyMismatch);
    }

    [Fact]
    public void CheckCoherence_ProteinBarWithPolyols_UsesPolyolEnergyFactor()
    {
        // Barretta: 45 g carboidrati di cui 40 g polioli → 4·30 + 4·5 + 2,4·40 + 9·10 + 2·5 = 336 kcal
        var bar = new Dictionary<string, decimal>
        {
            [Names.Energy] = 336m,
            [Names.Fat] = 10m,
            [Names.Carbohydrates] = 45m,
            [Names.Polyols] = 40m,
            [Names.Fibre] = 5m,
            [Names.Protein] = 30m,
        };

        Assert.DoesNotContain(FoodDraftCalculator.CheckCoherence(bar, FoodReferenceUnit.Grams), w => w.Code == FoodIssueCodes.EnergyMismatch);

        bar.Remove(Names.Polyols);
        Assert.Contains(FoodDraftCalculator.CheckCoherence(bar, FoodReferenceUnit.Grams), w => w.Code == FoodIssueCodes.EnergyMismatch);
    }

    [Fact]
    public void CheckCoherence_BeerWithAlcohol_UsesAlcoholEnergyFactor()
    {
        // Birra: 7·4 + 4·3,5 + 4·0,5 = 44 kcal
        var beer = new Dictionary<string, decimal>
        {
            [Names.Energy] = 43m,
            [Names.Carbohydrates] = 3.5m,
            [Names.Protein] = 0.5m,
            [Names.Alcohol] = 4m,
        };

        Assert.Empty(FoodDraftCalculator.CheckCoherence(beer, FoodReferenceUnit.Milliliters));
    }

    [Fact]
    public void CheckCoherence_SaltSodiumMismatchAndSubtotals_Warn()
    {
        var values = new Dictionary<string, decimal>
        {
            [Names.Fat] = 2m,
            [Names.SaturatedFat] = 5m,
            [Names.Carbohydrates] = 10m,
            [Names.Sugars] = 12m,
            [Names.Salt] = 3m,
            [Names.Sodium] = 100m,
        };

        var warnings = FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams);
        Assert.Contains(warnings, w => w.Code == FoodIssueCodes.SaturatedGreaterThanFat);
        Assert.Contains(warnings, w => w.Code == FoodIssueCodes.SugarsGreaterThanCarbohydrates);
        Assert.Contains(warnings, w => w.Code == FoodIssueCodes.SaltSodiumMismatch);
    }

    [Fact]
    public void CheckCoherence_MacroSumOver100_WarnsOnlyForGrams()
    {
        var values = new Dictionary<string, decimal> { [Names.Carbohydrates] = 80m, [Names.Protein] = 30m };

        Assert.NotEmpty(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams));
        Assert.Empty(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Milliliters));
    }

    [Fact]
    public void CheckCoherence_EveryRule_ReportsItsStableCode()
    {
        var values = new Dictionary<string, decimal>
        {
            [Names.Energy] = 900m,
            [Names.Fat] = 2m,
            [Names.SaturatedFat] = 5m,
            [Names.Carbohydrates] = 90m,
            [Names.Sugars] = 95m,
            [Names.Protein] = 30m,
            [Names.Salt] = 3m,
            [Names.Sodium] = 100m,
        };

        var codes = FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams).Select(w => w.Code).ToList();

        Assert.Contains(FoodIssueCodes.SaturatedGreaterThanFat, codes);
        Assert.Contains(FoodIssueCodes.SugarsGreaterThanCarbohydrates, codes);
        Assert.Contains(FoodIssueCodes.MacroSumOver100, codes);
        Assert.Contains(FoodIssueCodes.EnergyMismatch, codes);
        Assert.Contains(FoodIssueCodes.SaltSodiumMismatch, codes);
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void CheckCoherence_KeepsTheHumanReadableText()
    {
        var values = new Dictionary<string, decimal> { [Names.Fat] = 2m, [Names.SaturatedFat] = 5m };

        var warning = Assert.Single(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams));

        Assert.Equal("SAT_GT_FAT", warning.Code);
        Assert.StartsWith("Grassi saturi", warning.Message);
    }

    [Fact]
    public void StableCodes_MatchTheContract()
    {
        Assert.Equal("SAT_GT_FAT", FoodIssueCodes.SaturatedGreaterThanFat);
        Assert.Equal("SUGAR_GT_CARB", FoodIssueCodes.SugarsGreaterThanCarbohydrates);
        Assert.Equal("MACRO_GT_100", FoodIssueCodes.MacroSumOver100);
        Assert.Equal("KCAL_MISMATCH", FoodIssueCodes.EnergyMismatch);
        Assert.Equal("SALT_SODIUM_MISMATCH", FoodIssueCodes.SaltSodiumMismatch);
        Assert.Equal("UNCERTAIN_VALUE", FoodIssueCodes.UncertainValue);
        Assert.Equal("DUPLICATE_NAME", FoodIssueCodes.DuplicateName);
        Assert.Equal("SERVING_CONVERTED", FoodIssueCodes.ServingConverted);
    }

    [Fact]
    public void SeverityOf_ServingConversionIsInfo_OthersAreWarnings()
    {
        Assert.Equal(FoodIssueSeverity.Info, FoodIssueCodes.SeverityOf(FoodIssueCodes.ServingConverted));
        Assert.Equal(FoodIssueSeverity.Warning, FoodIssueCodes.SeverityOf(FoodIssueCodes.EnergyMismatch));
    }

    [Fact]
    public void MandatoryNutrients_AreTheSevenOfTheEuTable() =>
        Assert.Equivalent(
            new[] { Names.Energy, Names.Fat, Names.SaturatedFat, Names.Carbohydrates, Names.Sugars, Names.Protein, Names.Salt },
            FoodDraftCalculator.MandatoryNutrientNames);

    [Fact]
    public void ComputeToken_StableForSameData_ChangesWithAnyValue()
    {
        var token = FoodDraftCalculator.ComputeToken(Food(fat: 10m), null, _key);

        Assert.Equal(token, FoodDraftCalculator.ComputeToken(Food(fat: 10m), null, _key));
        Assert.NotEqual(token, FoodDraftCalculator.ComputeToken(Food(fat: 10.5m), null, _key));
        Assert.NotEqual(token, FoodDraftCalculator.ComputeToken(Food(fat: 10m), Guid.NewGuid(), _key));
        Assert.NotEqual(token, FoodDraftCalculator.ComputeToken(Food(fat: 10m, name: "Altro"), null, _key));
        Assert.True(FoodDraftCalculator.TokensMatch(token, token.ToUpperInvariant()));
        Assert.False(FoodDraftCalculator.TokensMatch(token, null));
    }

    [Fact]
    public void Validator_RequiresBasisWithNutrients_AndServingSizePerServing()
    {
        var validator = new FoodDraftValidator();
        var nutrients = new List<FoodDraftNutrient> { new() { Nutrient = "Grassi", Value = 5m, Unit = "g" } };

        Assert.False(validator.Validate(new FoodDraft { Name = "Test", Nutrients = nutrients }).IsValid);
        Assert.False(validator.Validate(new FoodDraft { Name = "Test", Nutrients = nutrients, Basis = NutrientBasis.PerServing }).IsValid);
        Assert.True(validator.Validate(new FoodDraft { Name = "Test", Nutrients = nutrients, Basis = NutrientBasis.PerServing, ServingSize = 30m }).IsValid);
        Assert.False(validator.Validate(new FoodDraft { Name = new string('x', 51) }).IsValid);
        Assert.False(validator.Validate(new FoodDraft { ReferenceUnit = "kg" }).IsValid);
    }

    [Fact]
    public void ResolveMeasures_PerServing_ProposesLabelServingAsMeasure()
    {
        var draft = new FoodDraft { Basis = NutrientBasis.PerServing, ServingSize = 30m };

        var planned = Assert.Single(FoodDraftCalculator.ResolveMeasures(draft, null));

        Assert.Equal(FoodDraftCalculator.LabelServingMeasureName, planned.Name);
        Assert.Equal(30m, planned.Grams);
        Assert.Equal(FoodDraftCalculator.MeasureOriginLabel, planned.Origin);
        Assert.False(planned.Exists);
    }

    [Fact]
    public void ResolveMeasures_Per100_ProposesNothing() =>
        Assert.Empty(FoodDraftCalculator.ResolveMeasures(new FoodDraft { Basis = NutrientBasis.Per100 }, null));

    [Fact]
    public void ResolveMeasures_PerServing_SkipsProposalWhenAMeasureHasThatWeight()
    {
        var draft = new FoodDraft
        {
            Basis = NutrientBasis.PerServing,
            ServingSize = 30m,
            Measures = [new FoodDraftMeasure { Name = "misurino", Grams = 30m }],
        };

        var planned = Assert.Single(FoodDraftCalculator.ResolveMeasures(draft, null));
        Assert.Equal("misurino", planned.Name);
        Assert.Equal(FoodDraftCalculator.MeasureOriginDraft, planned.Origin);

        var saved = new List<PortionMeasureDto> { new(Guid.NewGuid(), "scoop", 30m, 0) };
        Assert.Empty(FoodDraftCalculator.ResolveMeasures(new FoodDraft { Basis = NutrientBasis.PerServing, ServingSize = 30m }, saved));
    }

    [Fact]
    public void ResolveMeasures_DuplicateNameOnFood_IsMarkedAsExisting()
    {
        var saved = new List<PortionMeasureDto> { new(Guid.NewGuid(), "Misurino", 25m, 0) };
        var draft = new FoodDraft { Measures = [new FoodDraftMeasure { Name = " misurino ", Grams = 30m }] };

        var planned = Assert.Single(FoodDraftCalculator.ResolveMeasures(draft, saved));

        Assert.True(planned.Exists);
        Assert.Equal("misurino", planned.Name);
    }

    [Fact]
    public void ComputeToken_ChangesWithMeasures_AndIgnoresExistingOnes()
    {
        var baseToken = FoodDraftCalculator.ComputeToken(Food(fat: 10m), null, _key);
        var withMeasure = FoodDraftCalculator.ComputeToken(Food(fat: 10m), null, _key, [new PlannedMeasure("misurino", 30m, "draft", false)]);
        var withOther = FoodDraftCalculator.ComputeToken(Food(fat: 10m), null, _key, [new PlannedMeasure("misurino", 25m, "draft", false)]);
        var existingOnly = FoodDraftCalculator.ComputeToken(Food(fat: 10m), null, _key, [new PlannedMeasure("misurino", 30m, "draft", true)]);

        Assert.NotEqual(baseToken, withMeasure);
        Assert.NotEqual(withMeasure, withOther);
        Assert.Equal(baseToken, existingOnly);
    }

    [Fact]
    public void Validator_Measures_UseTheMeasureRules()
    {
        var validator = new FoodDraftValidator();
        static FoodDraft Draft(params FoodDraftMeasure[] m) => new() { Name = "Test", Measures = m };

        Assert.True(validator.Validate(Draft(new FoodDraftMeasure { Name = "misurino", Grams = 30m })).IsValid);
        Assert.False(validator.Validate(Draft(new FoodDraftMeasure { Name = "", Grams = 30m })).IsValid);
        Assert.False(validator.Validate(Draft(new FoodDraftMeasure { Name = new string('x', 51), Grams = 30m })).IsValid);
        Assert.False(validator.Validate(Draft(new FoodDraftMeasure { Name = "a", Grams = 0m })).IsValid);
        Assert.False(validator.Validate(Draft(new FoodDraftMeasure { Name = "a", Grams = 5001m })).IsValid);
        Assert.False(validator.Validate(Draft(
            new FoodDraftMeasure { Name = "Scoop", Grams = 30m },
            new FoodDraftMeasure { Name = "scoop", Grams = 20m })).IsValid);
    }

    private static FoodInfo Food(decimal fat, string name = "Fette biscottate") =>
        new(Guid.Empty, name, 100m, "8000000000001", null, _grams,
        [
            new NutrientsGetForFoodCreatingInfo { NutrientId = _fatId, Name = Names.Fat, UnitOfMeasureId = _grams, Quantity = fat },
            new NutrientsGetForFoodCreatingInfo { NutrientId = _kcalId, Name = Names.Energy, UnitOfMeasureId = _grams, Quantity = 410m },
        ]);
}
