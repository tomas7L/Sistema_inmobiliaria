using System.ComponentModel;
using System.Windows;

namespace Inmobiliaria.Desktop;

/// <summary>
/// Shown right after a login whose password is provisional (design Decision 10). It relays the view-model's success and
/// cancel into <see cref="Window.DialogResult"/>, and shakes the form when a change is refused (the canvas's
/// "CambiarClave"). The passwords reach the view-model through <see cref="Views.PasswordField"/>'s binding.
/// </summary>
public partial class ChangePasswordWindow : Window
{
    private readonly ChangePasswordViewModel _viewModel;

    public ChangePasswordWindow(ChangePasswordViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.PasswordChangeSucceeded += OnPasswordChangeSucceeded;
        _viewModel.Cancelled += OnCancelled;
        _viewModel.PropertyChanged += OnViewModelChanged;
        Loaded += (_, _) => CurrentInput.FocusInput();
    }

    private void OnPasswordChangeSucceeded(object? sender, EventArgs e)
    {
        DialogResult = true;
    }

    private void OnCancelled(object? sender, EventArgs e)
    {
        DialogResult = false;
    }

    /// <summary>A refusal shakes the form and puts the caret in the field it names.</summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ChangePasswordViewModel.ErrorMessage) || _viewModel.ErrorMessage is null)
        {
            return;
        }

        Views.FormShake.Shake(FormShift);
        var field = _viewModel.ErrorField switch
        {
            PasswordInput.Current => CurrentInput,
            PasswordInput.Repeat => RepeatInput,
            _ => NewInput,
        };
        field.FocusInput();
    }
}
