using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;

[Trait("Category", "Unit")]
public class McpCreateRecipeValidatorTest
{
    private readonly McpCreateRecipeRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_WithoutCookedWeight_IsValid() =>
        Assert.True(_validator.Validate(Request()).IsValid);

    [Fact]
    public void ValidRequest_WithCookedWeight_IsValid() =>
        Assert.True(_validator.Validate(Request(cookedWeight: 420m)).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.001)]
    [InlineData(10000)]
    public void CookedWeight_OutOfRange_IsInvalid(decimal weight) =>
        Assert.Contains("cookedWeightGrams", _validator.Validate(Request(cookedWeight: weight)).Errors.Keys);

    [Fact]
    public void Name_Empty_IsInvalid() =>
        Assert.Contains("name", _validator.Validate(Request(name: " ")).Errors.Keys);

    [Fact]
    public void Ingredients_Empty_IsInvalid() =>
        Assert.Contains("ingredients", _validator.Validate(Request(ingredients: [])).Errors.Keys);

    [Fact]
    public void Ingredients_DuplicateFood_IsInvalid()
    {
        var foodId = Guid.NewGuid();
        var ingredients = new List<RecipeIngredientDto> { new(foodId, 10m), new(foodId, 20m) };

        Assert.Contains("ingredients", _validator.Validate(Request(ingredients: ingredients)).Errors.Keys);
    }

    [Fact]
    public void NameAndCookedWeight_BothInvalid_ReportsBoth()
    {
        var errors = _validator.Validate(Request(name: "", cookedWeight: 0m)).Errors.Keys;

        Assert.Contains("name", errors);
        Assert.Contains("cookedWeightGrams", errors);
    }

    private static McpCreateRecipeRequest Request(
        string name = "Pizza Margherita",
        IList<RecipeIngredientDto>? ingredients = null,
        decimal? cookedWeight = null) =>
        new(name, ingredients ?? [new(Guid.NewGuid(), 250m), new(Guid.NewGuid(), 100m)], cookedWeight);
}
