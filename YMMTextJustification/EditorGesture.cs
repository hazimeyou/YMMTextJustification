using System.Windows;

namespace YMMTextJustification;

internal enum GestureKind { Move, Rotate, Scale, ScaleX, ScaleY, Width }

internal static class EditorGesture
{
    internal static TextSegment Apply(TextSegment original, GestureKind kind, Point start, Point current,
        Point origin, double zoom, double rotation, bool lockRatio)
    {
        if (new[] { start.X, start.Y, current.X, current.Y, origin.X, origin.Y, rotation }.Any(v => !double.IsFinite(v)))
            throw new ArgumentException("Invalid gesture coordinates.");
        if (!double.IsFinite(zoom) || zoom <= 0) throw new ArgumentException("Invalid zoom.");
        var delta = (current - start) / zoom;
        if (kind == GestureKind.Move)
            return original with { X = Math.Clamp(original.X + delta.X, -100000, 100000),
                Y = Math.Clamp(original.Y + delta.Y, -100000, 100000) };
        if (kind == GestureKind.Rotate)
        {
            var a = start - origin;
            var b = current - origin;
            if (a.Length < 1 || b.Length < 1) return original;
            double angle = (Math.Atan2(b.Y, b.X) - Math.Atan2(a.Y, a.X)) * 180 / Math.PI;
            return original with { Rotation = Math.Clamp(original.Rotation + angle, -3600, 3600) };
        }
        double radians = -rotation * Math.PI / 180;
        var from = start - origin;
        var to = current - origin;
        double fx = from.X * Math.Cos(radians) - from.Y * Math.Sin(radians);
        double fy = from.X * Math.Sin(radians) + from.Y * Math.Cos(radians);
        double tx = to.X * Math.Cos(radians) - to.Y * Math.Sin(radians);
        double ty = to.X * Math.Sin(radians) + to.Y * Math.Cos(radians);
        double xRatio = Math.Abs(fx) < 1 ? 1 : tx / fx;
        double yRatio = Math.Abs(fy) < 1 ? 1 : ty / fy;
        if (lockRatio)
        {
            double ratio = Math.Abs(xRatio - 1) >= Math.Abs(yRatio - 1) ? xRatio : yRatio;
            xRatio = yRatio = ratio;
        }
        return original with {
            ScaleX = kind == GestureKind.ScaleY ? original.ScaleX : Math.Clamp(original.ScaleX * xRatio, .01, 20),
            ScaleY = kind == GestureKind.ScaleX ? original.ScaleY : Math.Clamp(original.ScaleY * yRatio, .01, 20) };
    }
}
