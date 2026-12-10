using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;

[Trait("Category", "Unit")]
public class UpdateRecipeValidatorTest
{
    private readonly UpdateRecipeRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_IsValid() =>
        Assert.True(_validator.Validate(Request()).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Name_EmptyOrWhitespace_IsInvalid(string name) =>
        Assert.Contains("name", _validator.Validate(Request(name: name)).Errors.Keys);

    [Fact]
    public void Name_51Characters_IsInvalid() =>
        Assert.Contains("name", _validator.Validate(Request(name: new string('a', 51))).Errors.Keys);

    [Fact]
    public void Name_50Characters_IsValid() =>
        Assert.True(_validator.Validate(Request(name: new string('a', 50))).IsValid);

    [Fact]
    public void Ingredients_Empty_IsInvalid() =>
        Assert.Contains("ingredients", _validator.Validate(Request(ingredients: [])).Errors.Keys);

    [Fact]
    public void Ingredients_MoreThan100_IsInvalid()
    {
        var ingredients = Enumerable.Range(0, 101)
            .Select(_ => new RecipeIngredientDto(Guid.NewGuid(), 1m))
            .ToList();

        Assert.Contains("ingredients", _validator.Validate(Request(ingredients: ingredients)).Errors.Keys);
    }

    [Fact]
    public void Ingredient_EmptyFoodId_IsInvalid() =>
        Assert.Contains("ingredients",
            _validator.Validate(Request(ingredients: [new RecipeIngredientDto(Guid.Empty, 100m)])).Errors.Keys);

    [Fact]
    public void Ingredients_DuplicateFoodId_IsInvalid()
    {
        var foodId = Guid.NewGuid();
        var ingredients = new List<RecipeIngredientDto>
        {
            new(foodId, 100m),
            new(foodId, 50m),
        };

        Assert.Contains("ingredients", _validator.Validate(Request(ingredients: ingredients)).Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10000)]
    public void Ingredient_QuantityOutOfRange_IsInvalid(double grams) =>
        Assert.Contains("ingredients",
            _validator.Validate(Request(ingredients: [new RecipeIngredientDto(Guid.NewGuid(), (decimal)grams)])).Errors.Keys);

    [Fact]
    public void Ingredients_TotalOverMaxGrams_IsInvalid()
    {
        var ingredients = new List<RecipeIngredientDto>
        {
            new(Guid.NewGuid(), 6000m),
            new(Guid.NewGuid(), 6000m),
        };

        Assert.Contains("ingredients", _validator.Validate(Request(ingredients: ingredients)).Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.001)]
    [InlineData(10000)]
    public void CookedWeight_OutOfRange_IsInvalid(decimal weight) =>
        Assert.Contains("cookedWeightGrams", _validator.Validate(Request() with { CookedWeightGrams = weight }).Errors.Keys);

    [Fact]
    public void CookedWeight_AboveRawWeight_IsValid() =>
        Assert.True(_validator.Validate(Request() with { CookedWeightGrams = 400m }).IsValid);

    private static UpdateRecipeRequest Request(string name = "Pasta al pomodoro", IList<RecipeIngredientDto>? ingredients = null) =>
        new(name, ingredients ?? [new RecipeIngredientDto(Guid.NewGuid(), 100m), new RecipeIngredientDto(Guid.NewGuid(), 50m)]);
}
