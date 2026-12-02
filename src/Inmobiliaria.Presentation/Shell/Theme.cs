namespace Inmobiliaria.Presentation.Shell;

/// <summary>The designer's two palettes (canvas caja.css ".t-light" and ".t-dark").</summary>
public enum AppTheme
{
    Light,
    Dark,
}

/// <summary>Paints the application in a theme and remembers it on this PC. The desktop replaces its palette.</summary>
public interface IThemeSwitcher
{
    AppTheme Current { get; }

    void Apply(AppTheme theme);
}

/// <summary>
/// The theme this PC chose, in one small file under the user's local folder: never in the database, never per user (Tomás,
/// 2026-12-01). A PC that never chose, or whose file says anything else, is light.
/// </summary>
public sealed class ThemePreference
{
    private const string DarkWord = "oscuro";
    private const string LightWord = "claro";

    private readonly string _file;

    public ThemePreference(string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);
        _file = file;
    }

    public AppTheme Load()
    {
        try
        {
            return File.Exists(_file) && File.ReadAllText(_file).Trim() == DarkWord ? AppTheme.Dark : AppTheme.Light;
        }
        catch (IOException)
        {
            return AppTheme.Light;
        }
        catch (UnauthorizedAccessException)
        {
            return AppTheme.Light;
        }
    }

    /// <summary>Writes the choice; a PC that cannot write it keeps the theme for this session only.</summary>
    public void Save(AppTheme theme)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, theme == AppTheme.Dark ? DarkWord : LightWord);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
