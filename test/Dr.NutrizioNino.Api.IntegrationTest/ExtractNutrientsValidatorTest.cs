using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

[Trait("Category", "Unit")]
public class ExtractNutrientsValidatorTest
{
    private readonly ExtractNutrientsRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_WithDefaultMediaType_IsValid() =>
        Assert.True(_validator.Validate(new ExtractNutrientsRequest("aGVsbG8=", "anthropic")).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void EmptyBase64Image_IsInvalid(string? image) =>
        Assert.Contains("base64Image", _validator.Validate(new ExtractNutrientsRequest(image!, "anthropic")).Errors.Keys);

    [Fact]
    public void Base64ImageOverLimit_IsInvalid()
    {
        var max = ExtractNutrientsRequestValidator.MaxBase64ImageLength;
        Assert.True(_validator.Validate(new ExtractNutrientsRequest(new string('A', max), "anthropic")).IsValid);
        Assert.Contains("base64Image", _validator.Validate(new ExtractNutrientsRequest(new string('A', max + 1), "anthropic")).Errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void EmptyProviderKey_IsInvalid(string? provider) =>
        Assert.Contains("providerKey", _validator.Validate(new ExtractNutrientsRequest("aGVsbG8=", provider!)).Errors.Keys);
}
