using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Inmobiliaria.Presentation.CashDesk;

namespace Inmobiliaria.Desktop.Views;

/// <summary>
/// The cash desk, bound to <see cref="Inmobiliaria.Presentation.CashDesk.CashDeskViewModel"/>: the account search
/// beside the payment. No logic lives here (only where focus goes after clearing the search); money fields bind on lost focus, so a preview follows a finished
/// value rather than every keystroke (design D23).
/// </summary>
public partial class CashDeskView : UserControl
{
    public CashDeskView()
    {
        InitializeComponent();
    }

    // Focus only: what clearing does lives in AccountPickerViewModel.ClearCommand.
    private void OnClearClick(object sender, RoutedEventArgs e) => SearchInput.Focus();

    private void OnPickerKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || (sender as FrameworkElement)?.DataContext is not AccountPickerViewModel picker
            || !picker.ClearCommand.CanExecute(null))
        {
            return;
        }

        picker.ClearCommand.Execute(null);
        SearchInput.Focus();
        e.Handled = true;
    }
}
