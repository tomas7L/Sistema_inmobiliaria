using Inmobiliaria.Presentation.Common;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// The month picker beside every period field (Tomás, 2026-12-02: "un pequeño almanaque que contenga los meses y que el pueda
/// elegir, antes de tener que escribir"): a year with its twelve months, no month after the current one, and the month chosen
/// written back as the field already reads it.
/// </summary>
public class MonthPickerModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    [Fact]
    public void Opening_OnAnEmptyField_ShowsThisYear_WithNothingChosen()
    {
        var picker = new MonthPickerModel(() => Today);

        picker.Open(string.Empty);

        Assert.Equal(2026, picker.Year);
        Assert.Equal(12, picker.Months.Count);
        Assert.DoesNotContain(picker.Months, m => m.IsSelected);
    }

    [Theory]
    [InlineData("08/2024")]
    [InlineData("8/2024")]
    [InlineData(" 08/2024 ")]
    public void Opening_OnATypedMonth_ShowsItsYear_WithThatMonthChosen(string text)
    {
        var picker = new MonthPickerModel(() => Today);

        picker.Open(text);

        Assert.Equal(2024, picker.Year);
        Assert.Equal(8, Assert.Single(picker.Months, m => m.IsSelected).Month);
    }

    [Theory]
    [InlineData("13/2026")]
    [InlineData("agosto")]
    [InlineData("08/2031")]
    public void Opening_OnTextThatIsNoPastMonth_ShowsThisYear_WithNothingChosen(string text)
    {
        var picker = new MonthPickerModel(() => Today);

        picker.Open(text);

        Assert.Equal(2026, picker.Year);
        Assert.DoesNotContain(picker.Months, m => m.IsSelected);
    }

    [Fact]
    public void ThisYear_OffersMonthsUpToTheCurrentOne_AndNoLater()
    {
        var picker = new MonthPickerModel(() => new DateOnly(2026, 9, 15));

        picker.Open(string.Empty);

        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8, 9], picker.Months.Where(m => m.IsEnabled).Select(m => m.Month));
        Assert.False(picker.NextYearCommand.CanExecute(null));
    }

    [Fact]
    public void AnEarlierYear_OffersEveryMonth_AndCanGoForward()
    {
        var picker = new MonthPickerModel(() => Today);
        picker.Open(string.Empty);

        picker.PreviousYearCommand.Execute(null);

        Assert.Equal(2025, picker.Year);
        Assert.All(picker.Months, m => Assert.True(m.IsEnabled));
        Assert.True(picker.NextYearCommand.CanExecute(null));
    }

    [Fact]
    public void MovingYear_KeepsTheChosenMonthOnlyInItsOwnYear()
    {
        var picker = new MonthPickerModel(() => Today);
        picker.Open("03/2025");

        picker.NextYearCommand.Execute(null);

        Assert.Equal(2026, picker.Year);
        Assert.DoesNotContain(picker.Months, m => m.IsSelected);
    }

    [Fact]
    public void TheYear2000_IsTheEarliest()
    {
        var picker = new MonthPickerModel(() => Today);
        picker.Open("01/2000");

        Assert.False(picker.PreviousYearCommand.CanExecute(null));
    }

    [Fact]
    public void Months_AreNamedShortInSpanish()
    {
        var picker = new MonthPickerModel(() => Today);
        picker.Open(string.Empty);

        Assert.Equal(
            ["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"],
            picker.Months.Select(m => m.Label));
    }

    [Fact]
    public void ChoosingAMonth_GivesItAsTheFieldReadsIt_AndNothingForALaterOne()
    {
        var picker = new MonthPickerModel(() => new DateOnly(2026, 9, 15));
        picker.Open(string.Empty);

        Assert.Equal("03/2026", picker.TextFor(picker.Months[2]));
        Assert.Null(picker.TextFor(picker.Months[9]));
    }

    [Fact]
    public void TheCurrentDate_IsReadOnEachOpening()
    {
        var today = new DateOnly(2026, 12, 31);
        var picker = new MonthPickerModel(() => today);
        picker.Open(string.Empty);

        today = new DateOnly(2027, 1, 1);
        picker.Open(string.Empty);

        Assert.Equal(2027, picker.Year);
    }
}
