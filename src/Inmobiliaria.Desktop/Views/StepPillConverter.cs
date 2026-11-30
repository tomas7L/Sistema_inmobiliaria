using System.Globalization;
using System.Windows.Data;
using Inmobiliaria.Presentation.CashDesk;

namespace Inmobiliaria.Desktop.Views;

/// <summary>
/// One pill of the cash desk's step bar (the canvas's ".st"): "now" for the step on screen, "done" for those before it, "todo"
/// for those after. The parameter is the pill's step. The style paints each by this tag; nothing else is decided here.
/// </summary>
public sealed class StepPillConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DeskStep current || parameter is not DeskStep pill)
        {
            return "todo";
        }

        return current == pill ? "now" : current > pill ? "done" : "todo";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
