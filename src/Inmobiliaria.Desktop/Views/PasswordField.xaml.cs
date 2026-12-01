using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Inmobiliaria.Desktop.Views;

/// <summary>
/// A password input with the canvas's eye. <see cref="Password"/> binds two ways, because <see cref="PasswordBox"/> cannot be
/// bound (a WPF choice); the view-models already held the typed password as a string, relayed by the windows' code-behind,
/// so binding it here keeps nothing new in memory. <see cref="IsRevealed"/> binds too, so one eye can show every field of
/// a window at once, as the canvas's "CambiarClave" does.
/// </summary>
public partial class PasswordField : UserControl
{
    // The canvas's two icons: an eye while hidden (press to show), the eye struck through while shown (press to hide).
    private static readonly Geometry ShowIcon = Geometry.Parse(
        "M2,12 C4.5,7 8,5 12,5 C16,5 19.5,7 22,12 C19.5,17 16,19 12,19 C8,19 4.5,17 2,12 Z M12,9 A3,3 0 1 1 12,15 A3,3 0 1 1 12,9 Z");

    private static readonly Geometry HideIcon = Geometry.Parse(
        "M2,12 C4.5,7 8,5 12,5 C16,5 19.5,7 22,12 C19.5,17 16,19 12,19 C8,19 4.5,17 2,12 Z M12,9 A3,3 0 1 1 12,15 A3,3 0 1 1 12,9 Z M3,3 L21,21");

    public static readonly DependencyProperty PasswordProperty = DependencyProperty.Register(
        nameof(Password), typeof(string), typeof(PasswordField),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordChanged));

    public static readonly DependencyProperty IsRevealedProperty = DependencyProperty.Register(
        nameof(IsRevealed), typeof(bool), typeof(PasswordField),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsRevealedChanged));

    public static readonly DependencyProperty HasErrorProperty = DependencyProperty.Register(
        nameof(HasError), typeof(bool), typeof(PasswordField), new PropertyMetadata(false));

    /// <summary>Set while one input is copied into the other, so neither answers the copy.</summary>
    private bool _syncing;

    public PasswordField()
    {
        InitializeComponent();
        EyeIcon.Data = ShowIcon;
    }

    public string Password
    {
        get => (string)GetValue(PasswordProperty);
        set => SetValue(PasswordProperty, value);
    }

    public bool IsRevealed
    {
        get => (bool)GetValue(IsRevealedProperty);
        set => SetValue(IsRevealedProperty, value);
    }

    /// <summary>The canvas's ".inp-err": a 2 px border in the "bad" colour.</summary>
    public bool HasError
    {
        get => (bool)GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    /// <summary>Puts the caret in whichever input is showing.</summary>
    public void FocusInput()
    {
        if (IsRevealed)
        {
            Shown.Focus();
            Shown.CaretIndex = Shown.Text.Length;
        }
        else
        {
            Hidden.Focus();
        }
    }

    private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var field = (PasswordField)d;
        var value = (string?)e.NewValue ?? string.Empty;
        field._syncing = true;
        if (field.Hidden.Password != value)
        {
            field.Hidden.Password = value;
        }

        // The plain-text copy exists only while the operator asked to see it (gentle-ai review R1-001, 2026-12-01).
        if (field.IsRevealed && field.Shown.Text != value)
        {
            field.Shown.Text = value;
        }

        field._syncing = false;
    }

    private static void OnIsRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var field = (PasswordField)d;
        var revealed = (bool)e.NewValue;
        var hadFocus = field.IsKeyboardFocusWithin;
        field._syncing = true;
        field.Shown.Text = revealed ? field.Password : string.Empty;
        field._syncing = false;
        field.Shown.Visibility = revealed ? Visibility.Visible : Visibility.Collapsed;
        field.Hidden.Visibility = revealed ? Visibility.Collapsed : Visibility.Visible;
        field.EyeIcon.Data = revealed ? HideIcon : ShowIcon;
        if (hadFocus)
        {
            field.FocusInput();
        }
    }

    private void Hidden_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!_syncing)
        {
            Password = Hidden.Password;
        }
    }

    private void Shown_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_syncing)
        {
            Password = Shown.Text;
        }
    }

    private void Eye_Click(object sender, RoutedEventArgs e) => IsRevealed = !IsRevealed;
}
