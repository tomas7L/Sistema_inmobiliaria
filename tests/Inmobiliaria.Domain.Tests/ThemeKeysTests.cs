using System.Xml.Linq;

namespace Inmobiliaria.Domain.Tests;

/// <summary>
/// The desktop theme's dictionaries are merged into one, so a key used twice resolves to whichever was merged last. A
/// style named like a palette brush (both were "Theme.Select") made every hover that paints that brush throw at run time,
/// which no build or other test sees. The theme is read here as plain XML, so the check runs in the Linux CI job too.
/// </summary>
public class ThemeKeysTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The palettes are alternatives, one merged at a time with the styles, so each is checked with the styles alone.</summary>
    [Fact]
    public void EveryKeyOfTheTheme_IsUsedOnce_AcrossItsDictionaries()
    {
        var (palettes, styles) = Dictionaries();

        foreach (var palette in palettes)
        {
            var repeated = new[] { palette }.Concat(styles)
                .SelectMany(f => Keys(f).Select(key => (Key: key, File: Path.GetFileName(f))))
                .GroupBy(k => k.Key, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => $"{g.Key} ({string.Join(", ", g.Select(k => k.File))})")
                .ToList();

            Assert.Empty(repeated);
        }
    }

    /// <summary>
    /// Switching the theme replaces one palette with the other (Tomás, 2026-12-01: each PC picks light or dark), so a key
    /// missing from either leaves every element that reads it unpainted, with no error.
    /// </summary>
    [Fact]
    public void TheLightAndDarkPalettes_HoldTheSameKeys()
    {
        var (palettes, _) = Dictionaries();
        var names = palettes.Select(Path.GetFileName).ToList();
        Assert.Contains("Palette.Light.xaml", names);
        Assert.Contains("Palette.Dark.xaml", names);

        var light = Keys(palettes.Single(p => Path.GetFileName(p) == "Palette.Light.xaml")).ToHashSet(StringComparer.Ordinal);
        var dark = Keys(palettes.Single(p => Path.GetFileName(p) == "Palette.Dark.xaml")).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(light.Except(dark));
        Assert.Empty(dark.Except(light));
    }

    private static (List<string> Palettes, List<string> Styles) Dictionaries()
    {
        var themes = Path.Combine(RepositoryRoot(), "src", "Inmobiliaria.Desktop", "Themes");
        var files = Directory.GetFiles(themes, "*.xaml");
        Assert.NotEmpty(files);
        var palettes = files.Where(f => Path.GetFileName(f).StartsWith("Palette.", StringComparison.Ordinal)).ToList();
        return (palettes, files.Except(palettes).ToList());
    }

    private static IEnumerable<string> Keys(string file) =>
        XDocument.Load(file).Descendants().Select(e => e.Attribute(Xaml + "Key")?.Value).OfType<string>();

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Inmobiliaria.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Inmobiliaria.sln not found above the test binaries.");
    }
}
