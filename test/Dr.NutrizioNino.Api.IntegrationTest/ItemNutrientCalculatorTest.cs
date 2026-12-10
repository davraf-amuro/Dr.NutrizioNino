using Dr.NutrizioNino.Api.Services;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>Formula dei nutrienti di una voce di diario e dei grammi di una misura (calcolo puro, senza database).</summary>
[Trait("Category", "Unit")]
public class ItemNutrientCalculatorTest
{
    private static readonly Guid _kcal = Guid.NewGuid();
    private static readonly Guid _protein = Guid.NewGuid();

    [Fact]
    public void Calculate_Food_ScalesPerReferenceQuantity()
    {
        // 200 kcal e 10 g di proteine per 100 g, mangiati 150 g
        var result = ItemNutrientCalculator.Calculate([new(_kcal, 200m), new(_protein, 10m)], 100m, 150m);

        Assert.Equal(300m, result.Single(n => n.NutrientId == _kcal).Quantity);
        Assert.Equal(15m, result.Single(n => n.NutrientId == _protein).Quantity);
    }

    [Fact]
    public void Calculate_Recipe_ScalesOnEffectiveWeight()
    {
        // Totali della ricetta 750 kcal sul peso cotto di 300 g: 150 g valgono la metà
        var result = ItemNutrientCalculator.Calculate([new(_kcal, 750m)], 300m, 150m);

        Assert.Equal(375m, Assert.Single(result).Quantity);
    }

    [Fact]
    public void Calculate_RoundsToFourDecimals()
    {
        var result = ItemNutrientCalculator.Calculate([new(_kcal, 1m)], 3m, 1m);

        Assert.Equal(0.3333m, Assert.Single(result).Quantity);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-5, 100)]
    [InlineData(100, 0)]
    public void Calculate_WithNonPositiveReferenceOrGrams_ReturnsNothing(int reference, int grams) =>
        Assert.Empty(ItemNutrientCalculator.Calculate([new(_kcal, 200m)], reference, grams));

    [Theory]
    [InlineData(2, 20, 40)]
    [InlineData(0.5, 30, 15)]
    [InlineData(1.25, 18.4, 23)]
    public void GramsFromMeasure_MultipliesAndRoundsToOneDecimal(double quantity, double measureGrams, double expected) =>
        Assert.Equal((decimal)expected, ItemNutrientCalculator.GramsFromMeasure((decimal)quantity, (decimal)measureGrams));
}
