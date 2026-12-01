using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Inmobiliaria.Desktop.Views;

/// <summary>The ring that turns on a button while it waits. It turns only while shown.</summary>
public partial class BusySpinner : UserControl
{
    public BusySpinner()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) => Spin();
    }

    private void Spin()
    {
        if (!IsVisible)
        {
            Turn.BeginAnimation(RotateTransform.AngleProperty, null);
            return;
        }

        // Windows's "Show animations in Windows" setting; off, the ring turns slower rather than stopping.
        var turn = SystemParameters.ClientAreaAnimation ? TimeSpan.FromSeconds(0.7) : TimeSpan.FromSeconds(1.6);
        Turn.BeginAnimation(
            RotateTransform.AngleProperty,
            new DoubleAnimation(0, 360, new Duration(turn)) { RepeatBehavior = RepeatBehavior.Forever });
    }
}
