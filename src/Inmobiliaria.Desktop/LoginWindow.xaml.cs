using System.ComponentModel;
using System.Windows;
using Inmobiliaria.Desktop.Views;

namespace Inmobiliaria.Desktop;

/// <summary>
/// The first window the bootstrap ever shows (design Decision 10). Past construction it relays
/// <see cref="LoginViewModel.LoginSucceeded"/> into <see cref="Window.DialogResult"/>, so <c>App.xaml.cs</c> can read
/// <see cref="LoginViewModel.SuccessResult"/> once <c>ShowDialog()</c> returns, and shakes the form when a login is
/// refused (the canvas's "Login"). The password reaches the view-model through <see cref="PasswordField"/>'s binding.
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public LoginWindow(LoginViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.LoginSucceeded += OnLoginSucceeded;
        _viewModel.PropertyChanged += OnViewModelChanged;
    }

    private void OnLoginSucceeded(object? sender, EventArgs e)
    {
        DialogResult = true;
    }

    /// <summary>A refusal shakes the form and puts the caret back in the password; a wait does neither.</summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LoginViewModel.ErrorMessage) && _viewModel.HasPasswordError)
        {
            FormShake.Shake(FormShift);
            PasswordInput.FocusInput();
        }
    }
}
