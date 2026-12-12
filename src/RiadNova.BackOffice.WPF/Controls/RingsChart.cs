using System.Windows;
using System.Windows.Media;

namespace RiadNova.BackOffice.WPF.Controls;

public class RingsChart : FrameworkElement
{
    public static readonly DependencyProperty OuterValueProperty = Register(nameof(OuterValue), 0.0);
    public static readonly DependencyProperty InnerValueProperty = Register(nameof(InnerValue), double.NaN);
    public static readonly DependencyProperty OuterBrushProperty = Register(nameof(OuterBrush), (Brush)Brushes.RoyalBlue);
    public static readonly DependencyProperty InnerBrushProperty = Register(nameof(InnerBrush), (Brush)Brushes.SeaGreen);
    public static readonly DependencyProperty TrackBrushProperty = Register(nameof(TrackBrush), (Brush)Brushes.Gainsboro);

    public double OuterValue { get => (double)GetValue(OuterValueProperty); set => SetValue(OuterValueProperty, value); }
    public double InnerValue { get => (double)GetValue(InnerValueProperty); set => SetValue(InnerValueProperty, value); }
    public Brush OuterBrush { get => (Brush)GetValue(OuterBrushProperty); set => SetValue(OuterBrushProperty, value); }
    public Brush InnerBrush { get => (Brush)GetValue(InnerBrushProperty); set => SetValue(InnerBrushProperty, value); }
    public Brush TrackBrush { get => (Brush)GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }

    private static DependencyProperty Register<T>(string name, T fallback) => DependencyProperty.Register(
        name, typeof(T), typeof(RingsChart), new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0)
            return;

        var stroke = Math.Max(8, size * 0.075);
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var outer = (size - stroke) / 2;
        DrawRing(dc, center, outer, stroke, OuterValue, OuterBrush);

        if (!double.IsNaN(InnerValue))
            DrawRing(dc, center, outer - 1.9 * stroke, stroke, InnerValue, InnerBrush);
    }

    private void DrawRing(DrawingContext dc, Point center, double radius, double stroke, double value, Brush brush)
    {
        if (radius <= 0)
            return;

        dc.DrawEllipse(null, new Pen(TrackBrush, stroke), center, radius, radius);

        var fraction = Math.Clamp(double.IsNaN(value) ? 0 : value, 0, 1);
        var pen = new Pen(brush, stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (fraction >= 0.9999)
        {
            dc.DrawEllipse(null, pen, center, radius, radius);
            return;
        }

        var sweep = Math.Max(0.6, fraction * 360);
        var start = PointOn(center, radius, -90);
        var end = PointOn(center, radius, -90 + sweep);
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.ArcTo(end, new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private static Point PointOn(Point center, double radius, double angle)
    {
        var rad = angle * Math.PI / 180.0;
        return new Point(center.X + radius * Math.Cos(rad), center.Y + radius * Math.Sin(rad));
    }
}
