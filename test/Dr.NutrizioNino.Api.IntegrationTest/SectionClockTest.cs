using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Regola di deduzione della sezione dall'ora (SectionClock). Gli stessi casi sono in SectionPickerTest dell'app
/// Android: server e telefono devono proporre la stessa sezione.
/// </summary>
[Trait("Category", "Unit")]
public class SectionClockTest
{
    private static readonly IList<SimulationSectionDto> _sections =
    [
        Section("Colazione", 1, "05:00"),
        Section("Pranzo", 2, "12:00"),
        Section("Cena", 3, "19:00"),
        Section("Spuntino", 4, "10:00"),
        Section("Merenda", 5, "16:00"),
        Section("Pasto notturno", 6, "22:30"),
    ];

    [Theory]
    [InlineData("04:00", "Pasto notturno")]
    [InlineData("05:00", "Colazione")]
    [InlineData("10:45", "Spuntino")]
    [InlineData("12:00", "Pranzo")]
    [InlineData("15:59", "Pranzo")]
    [InlineData("16:00", "Merenda")]
    [InlineData("18:15", "Merenda")]
    [InlineData("19:00", "Cena")]
    [InlineData("22:30", "Pasto notturno")]
    [InlineData("02:00", "Pasto notturno")]
    public void Pick_FollowsStartTimes_AndWrapsAroundMidnight(string time, string expected) =>
        Assert.Equal(expected, SectionClock.Pick(_sections, TimeOnly.Parse(time))?.Name);

    [Fact]
    public void Pick_IgnoresSectionsWithoutTimeAndInactive()
    {
        var sections = new List<SimulationSectionDto>
        {
            Section("Colazione", 1, "05:00"),
            Section("Senza orario", 2, null),
            Section("Pranzo disattivato", 3, "12:00", isActive: false),
        };

        Assert.Equal("Colazione", SectionClock.Pick(sections, new TimeOnly(13, 0))?.Name);
    }

    [Fact]
    public void Pick_NoTimedSections_ReturnsNull()
    {
        Assert.Null(SectionClock.Pick([Section("Libera", 1, null)], new TimeOnly(9, 0)));
        Assert.Null(SectionClock.Pick([], new TimeOnly(9, 0)));
    }

    [Fact]
    public void Pick_SameStartTime_LowestDisplayOrderWins()
    {
        var sections = new List<SimulationSectionDto>
        {
            Section("Seconda", 2, "08:00"),
            Section("Prima", 1, "08:00"),
        };

        Assert.Equal("Prima", SectionClock.Pick(sections, new TimeOnly(9, 0))?.Name);
    }

    private static SimulationSectionDto Section(string name, int order, string? start, bool isActive = true) =>
        new(Guid.NewGuid(), name, order, isActive, start is null ? null : TimeOnly.Parse(start));
}
