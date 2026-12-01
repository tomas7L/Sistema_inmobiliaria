using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inmobiliaria.Domain.Access;
using Inmobiliaria.Infrastructure.Access;
using Inmobiliaria.Presentation.Login;

namespace Inmobiliaria.Desktop;

/// <summary>
/// Backs <c>ChangePasswordWindow</c>, in both of its two uses (design Decision 10's table):
/// forced, right after a login whose <see cref="IUserSession.MustChangePassword"/> is pending,
/// and voluntary, from anywhere already past login. <see cref="IsForced"/> is the only thing
/// that differs between the two — it toggles whether a Cancel option exists at all. Depends
/// only on <see cref="IPasswordService"/> and <see cref="IUserSession"/>.
/// </summary>
public sealed partial class ChangePasswordViewModel : ObservableObject
{
    private readonly IPasswordService _passwordService;
    private readonly IUserSession _session;

    [ObservableProperty]
    private string currentPassword = string.Empty;

    [ObservableProperty]
    private string newPassword = string.Empty;

    [ObservableProperty]
    private string confirmNewPassword = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    private bool isBusy;

    /// <summary>Whether the three passwords show as typed: one eye shows them all, as the canvas's.</summary>
    [ObservableProperty]
    private bool isPasswordShown;

    /// <summary>The field the last refusal belongs to, which the window outlines in red (the canvas's ".inp-err").</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHasError), nameof(NewHasError), nameof(RepeatHasError))]
    private PasswordInput? errorField;

    public bool CurrentHasError => ErrorField == PasswordInput.Current;

    public bool NewHasError => ErrorField == PasswordInput.New;

    public bool RepeatHasError => ErrorField == PasswordInput.Repeat;

    /// <summary>"Cambiar contraseña", or "Cambiando…" while saving.</summary>
    public string ButtonText => LoginTexts.ChangeButton(IsBusy);

    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// When <see langword="true"/> (the bootstrap's forced use), a Cancel option exists — but
    /// exercising it does NOT skip the requirement. It raises <see cref="Cancelled"/>, and
    /// design Decision 10 requires the caller to dispose the session and return to
    /// <c>LoginWindow</c>, never to fall through to <c>MainWindow</c> or anything else. When
    /// <see langword="false"/> (a voluntary change, already past login), there is nothing a
    /// Cancel needs to protect against, so no Cancel option is offered.
    /// </summary>
    public bool IsForced { get; }

    /// <summary>The signed-in user this change applies to — always the caller's own session (self-service only).</summary>
    public string DisplayName => _session.DisplayName;

    /// <summary>Raised exactly once, the moment the password change succeeds.</summary>
    public event EventHandler? PasswordChangeSucceeded;

    /// <summary>
    /// Raised only when <see cref="IsForced"/> is <see langword="true"/> and the user cancels
    /// instead of completing the change.
    /// </summary>
    public event EventHandler? Cancelled;

    public ChangePasswordViewModel(IPasswordService passwordService, IUserSession session, bool isForced)
    {
        ArgumentNullException.ThrowIfNull(passwordService);
        ArgumentNullException.ThrowIfNull(session);

        _passwordService = passwordService;
        _session = session;
        IsForced = isForced;
    }

    private bool CanChange() =>
        !IsBusy &&
        !string.IsNullOrWhiteSpace(CurrentPassword) &&
        !string.IsNullOrWhiteSpace(NewPassword) &&
        !string.IsNullOrWhiteSpace(ConfirmNewPassword);

    [RelayCommand(CanExecute = nameof(CanChange))]
    private async Task ChangeAsync()
    {
        ErrorMessage = null;
        ErrorField = null;

        if (!string.Equals(NewPassword, ConfirmNewPassword, StringComparison.Ordinal))
        {
            ErrorField = PasswordInput.Repeat;
            ErrorMessage = "Las contraseñas nuevas no coinciden.";
            return;
        }

        IsBusy = true;
        try
        {
            await _passwordService.ChangeOwnPasswordAsync(CurrentPassword, NewPassword);
            PasswordChangeSucceeded?.Invoke(this, EventArgs.Empty);
        }
        catch (PasswordChangeRefusedException refused)
        {
            // Spec "Re-Entering The Provisional Password Is Rejected" and gestion-de-usuarios
            // Requirement 9 (at least 8 characters, not the username). Nothing reached the database,
            // so a forced change stays pending; the message says which rule was broken.
            ErrorField = PasswordInput.New;
            ErrorMessage = refused.Refusal.OperatorText();
        }
        catch (Exception)
        {
            // Every other failure (e.g. a wrong current password rejected by PostgreSQL itself)
            // gets one generic message — this dialog draws no distinction the way login does,
            // because nothing here needs to hide whether an account exists.
            ErrorField = PasswordInput.Current;
            ErrorMessage = "No se pudo cambiar la contraseña. Verifique la contraseña actual.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanCancel() => IsForced;

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        Cancelled?.Invoke(this, EventArgs.Empty);
    }

    partial void OnCurrentPasswordChanged(string value) => ChangeCommand.NotifyCanExecuteChanged();

    partial void OnNewPasswordChanged(string value) => ChangeCommand.NotifyCanExecuteChanged();

    partial void OnConfirmNewPasswordChanged(string value) => ChangeCommand.NotifyCanExecuteChanged();

    partial void OnIsBusyChanged(bool value) => ChangeCommand.NotifyCanExecuteChanged();
}

/// <summary>Which of the three passwords a refusal is about.</summary>
public enum PasswordInput
{
    Current,
    New,
    Repeat,
}
