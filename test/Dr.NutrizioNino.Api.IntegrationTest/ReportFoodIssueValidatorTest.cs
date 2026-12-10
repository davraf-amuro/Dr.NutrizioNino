using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

[Trait("Category", "Unit")]
public class ReportFoodIssueValidatorTest
{
    private readonly ReportFoodIssueRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_IsValid() =>
        Assert.True(_validator.Validate(Request()).IsValid);

    [Theory]
    [InlineData("UNREADABLE_VALUE")]
    [InlineData("PHOTO_AMBIGUOUS")]
    [InlineData("STORE_MISSING")]
    public void StableSkillCodes_AreValid(string code) =>
        Assert.True(_validator.Validate(Request(code: code)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("lowercase")]
    [InlineData("WITH SPACE")]
    [InlineData("1_STARTS_WITH_DIGIT")]
    [InlineData("A")]
    public void MalformedCode_IsInvalid(string code) =>
        Assert.Contains("code", _validator.Validate(Request(code: code)).Errors.Keys);

    [Fact]
    public void CodeLongerThan40_IsInvalid() =>
        Assert.Contains("code", _validator.Validate(Request(code: new string('A', 41))).Errors.Keys);

    [Fact]
    public void Message_EmptyOrLongerThan400_IsInvalid()
    {
        Assert.Contains("message", _validator.Validate(Request(message: "  ")).Errors.Keys);
        Assert.Contains("message", _validator.Validate(Request(message: new string('x', 401))).Errors.Keys);
        Assert.True(_validator.Validate(Request(message: new string('x', 400))).IsValid);
    }

    [Theory]
    [InlineData("info", true)]
    [InlineData("warning", true)]
    [InlineData("error", true)]
    [InlineData("critical", false)]
    [InlineData("", false)]
    public void Severity_OnlyKnownValues(string severity, bool valid) =>
        Assert.Equal(valid, _validator.Validate(Request(severity: severity)).IsValid);

    [Fact]
    public void EmptyFoodIdOrBatchId_IsInvalid()
    {
        Assert.Contains("foodId", _validator.Validate(new ReportFoodIssueRequest { FoodId = Guid.Empty, Code = "X_Y", Message = "m" }).Errors.Keys);
        Assert.Contains("batchId", _validator.Validate(Request(batchId: Guid.Empty)).Errors.Keys);
    }

    private static ReportFoodIssueRequest Request(
        string code = "UNREADABLE_VALUE",
        string message = "Sodio non leggibile sulla foto.",
        string severity = FoodIssueSeverity.Warning,
        Guid? batchId = null) =>
        new()
        {
            FoodId = Guid.NewGuid(),
            Code = code,
            Message = message,
            Severity = severity,
            Nutrient = "Sodio",
            BatchId = batchId,
        };
}
