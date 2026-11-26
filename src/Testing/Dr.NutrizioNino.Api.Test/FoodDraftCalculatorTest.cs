using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Names = Dr.NutrizioNino.Api.Services.FoodDraftCalculator.NutrientNames;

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

        Assert.Contains(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams), w => w.Contains("Energia"));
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

        Assert.DoesNotContain(FoodDraftCalculator.CheckCoherence(bar, FoodReferenceUnit.Grams), w => w.Contains("Energia"));

        bar.Remove(Names.Polyols);
        Assert.Contains(FoodDraftCalculator.CheckCoherence(bar, FoodReferenceUnit.Grams), w => w.Contains("Energia"));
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
        Assert.Contains(warnings, w => w.StartsWith("Grassi saturi"));
        Assert.Contains(warnings, w => w.StartsWith("Zuccheri"));
        Assert.Contains(warnings, w => w.StartsWith("Sale"));
    }

    [Fact]
    public void CheckCoherence_MacroSumOver100_WarnsOnlyForGrams()
    {
        var values = new Dictionary<string, decimal> { [Names.Carbohydrates] = 80m, [Names.Protein] = 30m };

        Assert.NotEmpty(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Grams));
        Assert.Empty(FoodDraftCalculator.CheckCoherence(values, FoodReferenceUnit.Milliliters));
    }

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

    private static FoodInfo Food(decimal fat, string name = "Fette biscottate") =>
        new(Guid.Empty, name, 100m, "8000000000001", null, _grams,
        [
            new NutrientsGetForFoodCreatingInfo { NutrientId = _fatId, Name = Names.Fat, UnitOfMeasureId = _grams, Quantity = fat },
            new NutrientsGetForFoodCreatingInfo { NutrientId = _kcalId, Name = Names.Energy, UnitOfMeasureId = _grams, Quantity = 410m },
        ]);
}
