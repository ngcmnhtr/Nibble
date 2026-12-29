using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Nibble;

/// <summary>
/// Short fades and slides. Turned off when Windows animations are off.
/// </summary>
public static class Motion
{
    private static bool IsOn => SystemParameters.ClientAreaAnimation;

    // Animations have no start value, so a new one picks up from wherever the last one had got to.
    public static void MoveTo(UIElement element, double opacity, double offsetY, int milliseconds, Action? done = null)
    {
        if (element.RenderTransform is not TranslateTransform { IsFrozen: false } slide)
            element.RenderTransform = slide = new TranslateTransform();

        var time = TimeSpan.FromMilliseconds(IsOn ? milliseconds : 0);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(opacity, time) { EasingFunction = ease };
        if (done is not null) fade.Completed += (_, _) => done();

        element.BeginAnimation(UIElement.OpacityProperty, fade);
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offsetY, time) { EasingFunction = ease });
    }

    // Jumps to a hidden start, then moves into place.
    public static void Enter(UIElement element, double fromOffsetY, int milliseconds)
    {
        MoveTo(element, 0, fromOffsetY, 0);
        MoveTo(element, 1, 0, milliseconds);
    }

    public static void StartPulse(UIElement element)
    {
        if (!IsOn) return;
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0.45, TimeSpan.FromMilliseconds(800))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        });
    }

    public static void StopPulse(UIElement element) => element.BeginAnimation(UIElement.OpacityProperty, null);
}
