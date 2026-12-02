using System.Windows;
using System.Windows.Controls;
using Inmobiliaria.Presentation.Common;

namespace Inmobiliaria.Desktop.Views;

/// <summary>
/// The month picker of a period field (<see cref="MonthPickerModel"/>). It writes the chosen month into <see cref="Target"/>
/// and pushes it through the field's own binding, so the screen reads it exactly as if it had been typed, whatever the field's
/// UpdateSourceTrigger.
/// </summary>
public partial class MonthPickerButton : UserControl
{
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target), typeof(TextBox), typeof(MonthPickerButton));

    private readonly MonthPickerModel _model = new(() => DateOnly.FromDateTime(DateTime.Today));

    public MonthPickerButton()
    {
        InitializeComponent();
        Sheet.DataContext = _model;
    }

    /// <summary>The period field the chosen month is written into.</summary>
    public TextBox? Target
    {
        get => (TextBox?)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    private void OnOpening(object sender, RoutedEventArgs e) => _model.Open(Target?.Text);

    // A click on the icon while the months are open would close them on mouse-down and open them again on mouse-up.
    private void OnPopupOpened(object? sender, EventArgs e) => Toggle.IsHitTestVisible = false;

    private void OnPopupClosed(object? sender, EventArgs e) => Toggle.IsHitTestVisible = true;

    private void OnMonthChosen(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: MonthCell cell } || _model.TextFor(cell) is not { } text || Target is null)
        {
            return;
        }

        Toggle.IsChecked = false;
        Target.Text = text;
        Target.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        Target.Focus();
        Target.CaretIndex = text.Length;
    }
}
