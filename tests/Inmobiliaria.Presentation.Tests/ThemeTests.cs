using Inmobiliaria.Domain.Access;
using Inmobiliaria.Presentation.Shell;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// Light or dark, chosen inside the application and remembered by each PC, not by user nor in the database (Tomás, 2026-12-01:
/// "que cada PC recuerde su tema, sin tocar la base"; "que se pueda cambiar el tema dentro del sistema").
/// </summary>
public sealed class ThemeTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "inmobiliaria-theme-" + Guid.NewGuid().ToString("N"));

    private string File => Path.Combine(_folder, "tema.txt");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void APcThatNeverChose_IsLight()
    {
        Assert.Equal(AppTheme.Light, new ThemePreference(File).Load());
    }

    [Fact]
    public void TheChoice_IsRememberedOnThisPc_AndCreatesItsFolder()
    {
        new ThemePreference(File).Save(AppTheme.Dark);

        Assert.Equal(AppTheme.Dark, new ThemePreference(File).Load());

        new ThemePreference(File).Save(AppTheme.Light);

        Assert.Equal(AppTheme.Light, new ThemePreference(File).Load());
    }

    [Fact]
    public void AFileThatSaysSomethingElse_IsLight()
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, "azul");

        Assert.Equal(AppTheme.Light, new ThemePreference(File).Load());
    }

    /// <summary>gentle-ai review R3-003: a file another program holds open reads as light, and nothing is thrown.</summary>
    [Fact]
    public void AFileThatCannotBeRead_IsLight()
    {
        new ThemePreference(File).Save(AppTheme.Dark);

        using (System.IO.File.Open(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(AppTheme.Light, new ThemePreference(File).Load());
        }
    }

    /// <summary>gentle-ai review R3-003: a PC that cannot write the choice keeps it for the session, and nothing is thrown.</summary>
    [Fact]
    public void AChoiceThatCannotBeWritten_ThrowsNothing()
    {
        Directory.CreateDirectory(_folder);
        var aFile = Path.Combine(_folder, "not-a-folder");
        System.IO.File.WriteAllText(aFile, "x");
        var preference = new ThemePreference(Path.Combine(aFile, "tema.txt"));

        preference.Save(AppTheme.Dark);

        Assert.Equal(AppTheme.Light, preference.Load());
    }

    [Fact]
    public void TheMenu_OffersTheOtherTheme_AndSwitchesToIt()
    {
        var themes = new FakeThemeSwitcher();
        var shell = ShellWith(themes);

        Assert.True(shell.IsThemeOffered);
        Assert.Equal("Modo oscuro", shell.ThemeText);
        Assert.False(shell.IsDarkTheme);

        var changed = new List<string?>();
        shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        shell.ToggleThemeCommand.Execute(null);

        Assert.Equal([AppTheme.Dark], themes.Applied);
        Assert.Equal("Modo claro", shell.ThemeText);
        Assert.True(shell.IsDarkTheme);
        Assert.Contains(nameof(ShellViewModel.ThemeText), changed);
        Assert.Contains(nameof(ShellViewModel.IsDarkTheme), changed);

        shell.ToggleThemeCommand.Execute(null);

        Assert.Equal([AppTheme.Dark, AppTheme.Light], themes.Applied);
        Assert.Equal("Modo oscuro", shell.ThemeText);
    }

    [Fact]
    public void AShellOpenedInDark_OffersLight()
    {
        var shell = ShellWith(new FakeThemeSwitcher(AppTheme.Dark));

        Assert.Equal("Modo claro", shell.ThemeText);
        Assert.True(shell.IsDarkTheme);
    }

    [Fact]
    public void WithoutASwitcher_TheMenuOffersNoTheme()
    {
        var shell = new ShellViewModel(Session(), []);

        Assert.False(shell.IsThemeOffered);
        Assert.False(shell.ToggleThemeCommand.CanExecute(null));
    }

    private static IUserSession Session() => new UserSession(new AppUser(Guid.NewGuid(), "maria", "María Test"), UserRole.Empleado);

    private static ShellViewModel ShellWith(IThemeSwitcher themes) => new(Session(), [], themes: themes);

    private sealed class FakeThemeSwitcher(AppTheme current = AppTheme.Light) : IThemeSwitcher
    {
        public AppTheme Current { get; private set; } = current;

        public List<AppTheme> Applied { get; } = [];

        public void Apply(AppTheme theme)
        {
            Applied.Add(theme);
            Current = theme;
        }
    }
}
