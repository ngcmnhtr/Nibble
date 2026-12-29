using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Nibble;

/// <summary>
/// A border whose corners ease into the straight sides, instead of switching to part of a circle.
/// It uses one radius and one thickness for all four sides.
/// </summary>
public class SmoothBorder : Border
{
    // How far along each side the curve starts. This keeps it about as round as a circle of the same radius.
    private const double Reach = 2.3;

    protected override void OnRender(DrawingContext drawing)
    {
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var thickness = Math.Round(BorderThickness.Left * scale) / scale;
        var width = RenderSize.Width - thickness;
        var height = RenderSize.Height - thickness;
        if (width <= 0 || height <= 0) return;

        var pen = thickness > 0 && BorderBrush is not null ? new Pen(BorderBrush, thickness) : null;
        var curve = Math.Min(CornerRadius.TopLeft * Reach, Math.Min(width, height) / 2);
        drawing.DrawGeometry(Background, pen, Outline(new Rect(thickness / 2, thickness / 2, width, height), curve));
    }

    // Both control points sit on the corner, so each curve leaves its side with no sudden bend.
    private static StreamGeometry Outline(Rect box, double curve)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(box.Left + curve, box.Top), true, true);
            path.LineTo(new Point(box.Right - curve, box.Top), true, false);
            path.BezierTo(box.TopRight, box.TopRight, new Point(box.Right, box.Top + curve), true, false);
            path.LineTo(new Point(box.Right, box.Bottom - curve), true, false);
            path.BezierTo(box.BottomRight, box.BottomRight, new Point(box.Right - curve, box.Bottom), true, false);
            path.LineTo(new Point(box.Left + curve, box.Bottom), true, false);
            path.BezierTo(box.BottomLeft, box.BottomLeft, new Point(box.Left, box.Bottom - curve), true, false);
            path.LineTo(new Point(box.Left, box.Top + curve), true, false);
            path.BezierTo(box.TopLeft, box.TopLeft, new Point(box.Left + curve, box.Top), true, false);
        }
        shape.Freeze();
        return shape;
    }
}
