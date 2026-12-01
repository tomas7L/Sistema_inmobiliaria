using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Inmobiliaria.Desktop.Views;

/// <summary>
/// The canvas's ".shake": a refused form shakes sideways for 0.42 s, the swings shrinking (-9, 8, -6, 5, -3, 2 px). Nothing
/// moves when Windows asks for no animations ("Show animations in Windows" off), as the canvas's reduced-motion rule.
/// </summary>
public static class FormShake
{
    private static readonly double[] Swings = [0, -9, 8, -6, 5, -3, 2, 0];

    public static void Shake(TranslateTransform shift)
    {
        ArgumentNullException.ThrowIfNull(shift);
        if (!SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        var total = TimeSpan.FromSeconds(0.42);
        var animation = new DoubleAnimationUsingKeyFrames { Duration = total };
        for (var i = 0; i < Swings.Length; i++)
        {
            var at = i == Swings.Length - 1 ? 1.0 : i * 0.15;
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(Swings[i], KeyTime.FromTimeSpan(total * at)));
        }

        shift.BeginAnimation(TranslateTransform.XProperty, animation);
    }
}
