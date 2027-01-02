using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VToolsV4.RebarShopDrawing.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Services;

public static class RebarImageRenderer
{
    public static void Save(RebarDrawing drawing, ImageSettings settings, string path) => SaveIfAllowed(drawing, settings, path);

    internal static bool SaveIfAllowed(RebarDrawing drawing, ImageSettings settings, string path)
    {
        if (settings.Width < 50 || settings.Width > 10000 || settings.Height < 50 || settings.Height > 10000 ||
            settings.FontSize <= 0 || settings.Thickness <= 0)
            throw new InvalidOperationException(Translate("Rebar_InvalidOptions"));
        var all = drawing.Curves.Concat(drawing.Dimensions.Select(d => d.Curve))
            .SelectMany(c => (c.Samples ?? Array.Empty<DrawingPoint>()).Concat(new[] { c.Start, c.End })
                .Concat(c.Middle == null ? Array.Empty<DrawingPoint>() : new[] { c.Middle }))
            .ToList();
        // Compress long intervals independently on each axis so closed shapes stay connected.
        var shortLengths = drawing.Curves.Where(c => c.Middle == null).Select(c => Math.Sqrt(Math.Pow(c.End.X - c.Start.X, 2) +
            Math.Pow(c.End.Y - c.Start.Y, 2))).Where(x => x > 1e-6).OrderBy(x => x).ToArray();
        double cap = drawing.Measures.Count > 0 || shortLengths.Length == 0
            ? double.MaxValue : shortLengths[shortLengths.Length / 2] * 3;
        Func<double, double> compressX = Compress(all.Select(p => p.X), cap);
        Func<double, double> compressY = Compress(all.Select(p => p.Y), cap);
        double minX = all.Min(p => compressX(p.X)), maxX = all.Max(p => compressX(p.X));
        double minY = all.Min(p => compressY(p.Y)), maxY = all.Max(p => compressY(p.Y));
        FormattedText Text(string value) => new(value,
            CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Arial"),
            FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), settings.FontSize, Brushes.Black, 1);
        var texts = drawing.Dimensions.Select(d => Text(RebarLengthFormatter.Format(d, drawing, settings.Unit))).ToList();
        var captions = new List<FormattedText>();
        if (drawing.IsSpatial) captions.Add(Text("3D"));
        foreach (var measure in drawing.Measures)
        {
            string Value(double value) => measure.Kind == MeasureKind.Degrees
                ? value.ToString("0.##", CultureInfo.CurrentCulture) + "°"
                : RebarLengthFormatter.FormatMeasureValue(value, measure.Kind, drawing, settings.Unit);
            string prefix = measure.Symbol + (measure.Kind switch
            {
                MeasureKind.ApproximateLength => "≈",
                MeasureKind.RepeatedLength => "",
                _ => "="
            });
            string low = Value(measure.Min), high = Value(measure.Max);
            string range = low == high ? low : low + "–" + high;
            if (measure.Kind == MeasureKind.RepeatedLength && low != high) range = "(" + range + ")";
            var caption = Text(prefix + range);
            if (caption.Width > settings.Width - 8 && low != high)
            {
                captions.Add(Text(prefix + low + "–"));
                captions.Add(Text(high));
            }
            else captions.Add(caption);
        }
        double plotHeight = settings.Height - captions.Sum(t => t.Height + 2);
        double marginX = Math.Max(settings.Thickness + 4, texts.Count == 0 ? 0 : texts.Max(t => t.Width) / 2 + settings.FontSize + settings.Thickness + 5);
        double marginY = captions.Count == 0 ? Math.Max(settings.Thickness + 4, settings.FontSize * 2 + 5) : settings.Thickness + 5;
        double availableX = settings.Width - 2 * marginX;
        double availableY = plotHeight - 2 * marginY;
        if (availableX <= 0 || availableY <= 0 || captions.Any(t => t.Width > settings.Width - 8))
            throw new InvalidOperationException(Translate("Rebar_ImageTooSmall"));
        double scale = Math.Min(availableX / Math.Max(1e-8, maxX - minX), availableY / Math.Max(1e-8, maxY - minY));
        Point Map(DrawingPoint p) => new(settings.Width / 2.0 + (compressX(p.X) - (minX + maxX) / 2) * scale,
            plotHeight / 2.0 - (compressY(p.Y) - (minY + maxY) / 2) * scale);
        var visual = new DrawingVisual();
        using (DrawingContext dc = visual.RenderOpen())
        {
            var pen = new Pen(Brushes.Red, settings.Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            foreach (DrawingCurve c in drawing.Curves)
            {
                Point a = Map(c.Start), b = Map(c.End);
                if (c.Middle == null) dc.DrawLine(pen, a, b);
                else
                {
                    var figure = new PathFigure { StartPoint = a, IsFilled = false };
                    var points = (c.Samples ?? new[] { c.Start, c.Middle, c.End }).Skip(1).Select(Map);
                    figure.Segments.Add(new PolyLineSegment(points, true));
                    dc.DrawGeometry(null, pen, new PathGeometry(new[] { figure }));
                }
            }
            double captionY = plotHeight / 2 + (maxY - minY) * scale / 2 + marginY - 2;
            foreach (var caption in captions)
            {
                dc.DrawText(caption, new Point((settings.Width - caption.Width) / 2, captionY));
                captionY += caption.Height + 2;
            }
            var occupied = new List<Rect>();
            var lineBounds = drawing.Curves.SelectMany(c =>
            {
                var points = (c.Samples ?? new[] { c.Start, c.End }).Select(Map).ToArray();
                return points.Zip(points.Skip(1), (a, b) =>
                {
                    var rect = new Rect(a, b);
                    rect.Inflate(settings.Thickness / 2.0, settings.Thickness / 2.0);
                    return rect;
                });
            }).ToList();
            for (int i = 0; i < texts.Count; i++)
            {
                var c = drawing.Dimensions[i].Curve;
                var text = texts[i];
                Point a = Map(c.Start), b = Map(c.End);
                Point middle = c.Middle == null ? new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2) : Map(c.Middle);
                Vector tangent = b - a;
                if (tangent.Length < 1e-6) tangent = new Vector(1, 0);
                tangent.Normalize();
                Vector normal = new(-tangent.Y, tangent.X);
                Rect Label(Point center) => new(center.X - text.Width / 2, center.Y - text.Height / 2, text.Width, text.Height);
                var candidates = new List<Rect>();
                foreach (int step in new[] { 1, -1, 2, -2, 3, -3 })
                    candidates.Add(Label(middle + normal * (step * (settings.FontSize + settings.Thickness))));
                Rect bounds = new(0, 0, settings.Width, settings.Height);
                bool Fits(Rect r) => bounds.Contains(r) && !occupied.Any(o => o.IntersectsWith(r));
                var fitting = candidates.Where(Fits).ToList();
                if (fitting.Count == 0 && c.Middle == null)
                {
                    foreach (double fraction in new[] { 0.25, 0.75 })
                        foreach (int step in new[] { 1, -1, 2, -2 })
                        {
                            var label = Label(a + fraction * (b - a) + normal * (step * (settings.FontSize + settings.Thickness)));
                            if (Fits(label)) fitting.Add(label);
                        }
                }
                Rect chosen = fitting.FirstOrDefault(r => !lineBounds.Any(line => line.IntersectsWith(r)));
                if (chosen.Width == 0) chosen = fitting.FirstOrDefault();
                if (chosen.Width == 0)
                    throw new InvalidOperationException(Translate("Rebar_ImageTooSmall"));
                occupied.Add(chosen);
                dc.DrawRectangle(Brushes.White, null, chosen);
                dc.DrawText(text, chosen.TopLeft);
            }
        }
        Rect content = visual.ContentBounds;
        content.Inflate(4, 4);
        content.Intersect(new Rect(0, 0, settings.Width, settings.Height));
        int width = Math.Max(1, (int)Math.Ceiling(content.Width));
        int height = Math.Max(1, (int)Math.Ceiling(content.Height));
        var background = new DrawingVisual();
        using (DrawingContext dc = background.RenderOpen())
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
        visual.Transform = new TranslateTransform(-content.X, -content.Y);
        var canvas = new ContainerVisual();
        canvas.Children.Add(background);
        canvas.Children.Add(visual);
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(canvas);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(temp)) encoder.Save(stream);
            if (File.Exists(path))
            {
                if (!settings.Overwrite) return false;
                File.Replace(temp, path, null);
            }
            else File.Move(temp, path);
            return true;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static Func<double, double> Compress(IEnumerable<double> coordinates, double cap)
    {
        var points = coordinates.Distinct().OrderBy(x => x).ToArray();
        var mapped = new Dictionary<double, double>();
        double offset = 0;
        for (int i = 0; i < points.Length; i++)
        {
            if (i > 0) offset += Math.Min(points[i] - points[i - 1], cap);
            mapped[points[i]] = offset;
        }
        return value => mapped[value];
    }
}

