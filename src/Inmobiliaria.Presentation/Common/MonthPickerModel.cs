using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Inmobiliaria.Presentation.Common;

/// <summary>One month in the picker's grid.</summary>
public sealed record MonthCell(int Month, string Label, bool IsEnabled, bool IsSelected);

/// <summary>
/// The month picker beside a period field (Tomás, 2026-12-02: "un pequeño almanaque que contenga los meses y que el pueda elegir,
/// antes de tener que escribir"). It shows one year's twelve months and offers none after the current month, since every period
/// field refuses a later one. It only helps typing: the month chosen is written into the field as text, and the field's own
/// screen still reads and checks it, so typing by hand keeps working exactly as before.
/// </summary>
public sealed partial class MonthPickerModel : ObservableObject
{
    /// <summary>The earliest year offered: the Índices screen refuses any year before it.</summary>
    public const int EarliestYear = 2000;

    private static readonly string[] Labels = ["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"];
    private static readonly string[] Formats = ["MM/yyyy", "M/yyyy"];

    private readonly Func<DateOnly> _today;
    private DateOnly _current;
    private (int Year, int Month)? _chosen;

    public MonthPickerModel(Func<DateOnly> today)
    {
        _today = today;
        _current = today();
        _year = _current.Year;
        Rebuild();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousYearCommand), nameof(NextYearCommand))]
    private int _year;

    public ObservableCollection<MonthCell> Months { get; } = [];

    /// <summary>Starts from what the field holds: a month it can read, not after this one, opens on its year, chosen.</summary>
    public void Open(string? fieldText)
    {
        _current = _today();
        _chosen = null;
        if (DateOnly.TryParseExact(fieldText?.Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var typed)
            && typed.Year >= EarliestYear
            && !IsLater(typed.Year, typed.Month))
        {
            _chosen = (typed.Year, typed.Month);
        }

        Year = _chosen?.Year ?? _current.Year;
        Rebuild();
    }

    /// <returns>The month as the period fields read it ("03/2026"), or null for a month that cannot be chosen.</returns>
    public string? TextFor(MonthCell cell) =>
        cell.IsEnabled ? $"{cell.Month:00}/{Year}" : null;

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void PreviousYear() => Year--;

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void NextYear() => Year++;

    private bool CanGoBack() => Year > EarliestYear;

    private bool CanGoForward() => Year < _current.Year;

    partial void OnYearChanged(int value) => Rebuild();

    private bool IsLater(int year, int month) =>
        year > _current.Year || (year == _current.Year && month > _current.Month);

    private void Rebuild()
    {
        Months.Clear();
        for (var month = 1; month <= 12; month++)
        {
            Months.Add(new MonthCell(month, Labels[month - 1], !IsLater(Year, month), _chosen == (Year, month)));
        }
    }
}
