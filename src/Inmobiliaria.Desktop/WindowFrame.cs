using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Inmobiliaria.Presentation.Shell;

namespace Inmobiliaria.Desktop;

/// <summary>
/// The window's own bar, which Windows draws (Tomás, 2026-12-01: "al menos que se vea el nombre de la inmo y el logo"): the
/// agency's logo as its icon, and the bar dark while the theme is dark, so it does not stand out as a white strip.
/// </summary>
public static class WindowFrame
{
    /// <summary>Windows 11 and Windows 10 20H1 or later: DWMWA_USE_IMMERSIVE_DARK_MODE.</summary>
    private const int DarkTitleBar = 20;

    /// <summary>Windows 11 only: DWMWA_CAPTION_COLOR and DWMWA_TEXT_COLOR. An older Windows keeps its own colours.</summary>
    private const int CaptionColor = 35;

    private const int CaptionTextColor = 36;

    private static BitmapFrame? _logo;

    /// <summary>Set once the logo could not be read, so later windows do not try again.</summary>
    private static bool _logoFailed;

    /// <summary>Gives every window the logo and the bar of the current theme, as each one opens.</summary>
    public static void DressEveryWindow(Func<AppTheme> theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) =>
        {
            var window = (Window)sender;
            window.Icon ??= Logo();
            PaintBar(window, theme());
        }));
    }

    /// <summary>Repaints the bar of every open window, after the theme changed.</summary>
    public static void PaintOpenWindows(AppTheme theme)
    {
        foreach (Window window in Application.Current.Windows)
        {
            PaintBar(window, theme);
        }
    }

    private static void PaintBar(Window window, AppTheme theme)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var dark = theme == AppTheme.Dark ? 1 : 0;

        // An older Windows ignores these attributes and keeps its own bar; nothing else depends on them.
        _ = DwmSetWindowAttribute(handle, DarkTitleBar, ref dark, sizeof(int));

        // The bar in the screens' own background and ink (Tomás, 2026-12-01), read from the palette now in use.
        if (Colour("Theme.Background") is { } back)
        {
            _ = DwmSetWindowAttribute(handle, CaptionColor, ref back, sizeof(int));
        }

        if (Colour("Theme.Ink") is { } ink)
        {
            _ = DwmSetWindowAttribute(handle, CaptionTextColor, ref ink, sizeof(int));
        }
    }

    /// <summary>A palette brush as the COLORREF Windows takes: 0x00BBGGRR.</summary>
    private static int? Colour(string key) =>
        Application.Current.TryFindResource(key) is System.Windows.Media.SolidColorBrush { Color: var c }
            ? c.R | (c.G << 8) | (c.B << 16)
            : null;

    /// <summary>
    /// The agency's logo, beside the executable (Assets/agency-logo.png); none when the file is missing or cannot be read.
    /// A damaged logo leaves the window's default icon and is recorded, never thrown: it opens before the login (gentle-ai
    /// review R3-001, R4-001).
    /// </summary>
    private static BitmapFrame? Logo()
    {
        if (_logo is not null || _logoFailed)
        {
            return _logo;
        }

        var file = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "agency-logo.png");
        try
        {
            if (System.IO.File.Exists(file))
            {
                _logo = BitmapFrame.Create(new Uri(file, UriKind.Absolute), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException or NotSupportedException
                                              or System.IO.FileFormatException or ArgumentException)
        {
            _logoFailed = true;
            Presentation.Common.OperationRunner.DefaultErrorLog.Record("Window icon", exception);
        }

        return _logo;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
