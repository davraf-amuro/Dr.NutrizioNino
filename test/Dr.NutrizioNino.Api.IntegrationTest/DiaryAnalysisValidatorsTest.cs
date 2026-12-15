using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

[Trait("Category", "Unit")]
public class DiaryAnalysisValidatorsTest
{
    private static readonly DateOnly _day = new(2026, 12, 1);

    private readonly DiaryDaysQueryValidator _days = new();
    private readonly DiaryAnalysisQueryValidator _analysis = new();

    [Fact]
    public void Days_ValidRange_IsValid()
    {
        Assert.True(_days.Validate(new DiaryDaysQuery(_day, _day.AddDays(30))).IsValid);
        Assert.True(_days.Validate(new DiaryDaysQuery(_day, _day)).IsValid);
    }

    [Fact]
    public void Days_FromAfterTo_IsInvalid() =>
        Assert.Contains("from", _days.Validate(new DiaryDaysQuery(_day.AddDays(1), _day)).Errors.Keys);

    [Fact]
    public void Days_RangeAtTheLimit_IsValid_AboveIt_IsNot()
    {
        var max = DiaryDaysQueryValidator.MaxRangeDays;

        Assert.True(_days.Validate(new DiaryDaysQuery(_day, _day.AddDays(max - 1))).IsValid);
        Assert.Contains("to", _days.Validate(new DiaryDaysQuery(_day, _day.AddDays(max))).Errors.Keys);
    }

    [Fact]
    public void Analysis_OneToMaxDistinctDays_IsValid()
    {
        Assert.True(_analysis.Validate(new DiaryAnalysisQuery([_day])).IsValid);
        Assert.True(_analysis.Validate(new DiaryAnalysisQuery(Enumerable.Range(0, DiaryAnalysisQueryValidator.MaxDays).Select(_day.AddDays).ToList())).IsValid);
    }

    [Fact]
    public void Analysis_NoDays_IsInvalid() =>
        Assert.Contains("days", _analysis.Validate(new DiaryAnalysisQuery([])).Errors.Keys);

    [Fact]
    public void Analysis_MoreThanMaxDays_IsInvalid() =>
        Assert.Contains("days", _analysis.Validate(new DiaryAnalysisQuery(Enumerable.Range(0, DiaryAnalysisQueryValidator.MaxDays + 1).Select(_day.AddDays).ToList())).Errors.Keys);

    [Fact]
    public void Analysis_DuplicateDays_IsInvalid() =>
        Assert.Contains("days", _analysis.Validate(new DiaryAnalysisQuery([_day, _day.AddDays(1), _day])).Errors.Keys);
}
