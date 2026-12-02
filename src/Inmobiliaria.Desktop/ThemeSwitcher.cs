using System.IO;
using System.Windows;
using Inmobiliaria.Presentation.Shell;

namespace Inmobiliaria.Desktop;

/// <summary>
/// Paints the application light or dark by replacing its palette dictionary, and remembers the choice on this PC
/// (<c>%LOCALAPPDATA%\SistemaInmobiliaria\tema.txt</c>, beside the error log). Every themed brush is read with
/// DynamicResource, so every open window repaints at once. The recibo keeps its own colours: it is printed on white paper.
/// </summary>
public sealed class ThemeSwitcher : IThemeSwitcher
{
    private const string PalettePrefix = "Themes/Palette.";

    private readonly ThemePreference _preference;

    public ThemeSwitcher(ThemePreference preference)
    {
        ArgumentNullException.ThrowIfNull(preference);
        _preference = preference;
    }

    /// <summary>This PC's choice, in the user's local folder.</summary>
    public static ThemePreference ThisPc() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SistemaInmobiliaria", "tema.txt"));

    public AppTheme Current { get; private set; } = AppTheme.Light;

    /// <summary>Paints the theme this PC chose, before the first window opens.</summary>
    public void ApplySaved() => Paint(_preference.Load());

    public void Apply(AppTheme theme)
    {
        Paint(theme);
        _preference.Save(theme);
    }

    private void Paint(AppTheme theme)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        // Found by its file name, however App.xaml spells the path. Without one, the application stays as App.xaml painted it,
        // and that is recorded rather than thrown before the login (gentle-ai review R3-002).
        var palette = dictionaries.FirstOrDefault(d => d.Source?.OriginalString.Contains("Palette.", StringComparison.Ordinal) == true);
        if (palette is null)
        {
            Presentation.Common.OperationRunner.DefaultErrorLog.Record(
                "Theme", new InvalidOperationException("App.xaml merges no Themes/Palette.*.xaml; the theme was not changed."));
            return;
        }

        var source = new Uri($"{PalettePrefix}{(theme == AppTheme.Dark ? "Dark" : "Light")}.xaml", UriKind.Relative);
        if (palette.Source != source)
        {
            dictionaries[dictionaries.IndexOf(palette)] = new ResourceDictionary { Source = source };
        }

        Current = theme;
        WindowFrame.PaintOpenWindows(theme);
    }
}
