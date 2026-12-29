using System.Windows;
using System.Windows.Controls;

namespace Nibble;

/// <summary>
/// Lays items out side by side, each as wide as its share. Small ones keep enough room for their label.
/// </summary>
public class SharePanel : Panel
{
    private const double Gap = 4;
    private const double SmallestWidth = 100;

    public static readonly DependencyProperty ShareProperty = DependencyProperty.RegisterAttached(
        "Share", typeof(double), typeof(SharePanel),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static double GetShare(DependencyObject item) => (double)item.GetValue(ShareProperty);
    public static void SetShare(DependencyObject item, double value) => item.SetValue(ShareProperty, value);

    protected override Size MeasureOverride(Size available)
    {
        var widths = GetWidths(double.IsInfinity(available.Width) ? 0 : available.Width);
        double height = 0;
        for (var i = 0; i < widths.Length; i++)
        {
            InternalChildren[i].Measure(new Size(widths[i], available.Height));
            height = Math.Max(height, InternalChildren[i].DesiredSize.Height);
        }
        return new Size(0, height); // Takes whatever width it is given.
    }

    protected override Size ArrangeOverride(Size final)
    {
        var widths = GetWidths(final.Width);
        double x = 0;
        for (var i = 0; i < widths.Length; i++)
        {
            InternalChildren[i].Arrange(new Rect(x, 0, widths[i], final.Height));
            x += widths[i] + Gap;
        }
        return final;
    }

    private double[] GetWidths(double total)
    {
        var count = InternalChildren.Count;
        if (count == 0) return [];

        var space = Math.Max(0, total - Gap * (count - 1));
        var smallest = Math.Min(SmallestWidth, space / count);
        var spare = space - smallest * count;

        // Only what an item needs beyond the smallest width counts towards the spare room.
        var extra = InternalChildren.Cast<UIElement>()
            .Select(child => Math.Max(0, GetShare(child) * space - smallest)).ToArray();
        var sum = extra.Sum();
        return extra.Select(e => smallest + (sum == 0 ? spare / count : e / sum * spare)).ToArray();
    }
}
