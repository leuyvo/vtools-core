using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using VToolsV4.Core.Logging;
using VToolsV4.RebarShopDrawing.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Views;

internal sealed class RebarPlacementOverlay : IDisposable
{
    internal sealed record Bar(long Id, string Name, string Diameter);

    private const int PopupWindow = unchecked((int)0x80000000);
    private const int TransparentToolWindow = 0x08000000 | 0x00000080 | 0x00000020;
    private const int ShowWithoutActivation = 4;
    private const int WmNcHitTest = 0x0084;
    private readonly HwndSource source;
    private readonly IntPtr owner;
    private readonly Canvas canvas = new() { IsHitTestVisible = false, ClipToBounds = true };
    private readonly DockPanel content = new() { IsHitTestVisible = false };
    private readonly TextBlock prompt = new() { TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel bars = new();
    private readonly Path outline = new() { StrokeThickness = 2.5, StrokeDashArray = [3, 2] };
    private readonly TranslateTransform cursorOffset = new();
    private readonly DispatcherTimer timer;

    public static RebarPlacementOverlay? TryCreate(IntPtr owner, Int32Rect bounds, string viewName, string lineStyle, DrawingUnit unit)
    {
        if (owner == IntPtr.Zero || bounds.Width < 360 || bounds.Height < 200)
            return null;

        try
        {
            return new RebarPlacementOverlay(owner, bounds, viewName, lineStyle, unit);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            LogManagerProvider.Current.Info(LogFeatures.RebarShopDrawing, $"Rebar Shape: preview unavailable. {ex.Message}");
            return null;
        }
    }

    private RebarPlacementOverlay(IntPtr owner, Int32Rect bounds, string viewName, string lineStyle, DrawingUnit unit)
    {
        this.owner = owner;
        var root = new Grid { IsHitTestVisible = false };
        root.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/VToolsCore;component/Resources/BatchToolStyles.xaml", UriKind.Relative)
        });
        TextElementStyle(root);
        root.Children.Add(canvas);
        root.Children.Add(content);

        var tools = new WrapPanel();
        var title = new TextBlock { Text = Translate("Ribbon_RebarShape"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 16, 0) };
        tools.Children.Add(title);
        tools.Children.Add(new TextBlock { Text = $"{viewName}  •  {lineStyle}  •  {unit}", TextTrimming = TextTrimming.CharacterEllipsis });
        var toolbar = Panel(tools, "BatchToolTitleBackground");
        DockPanel.SetDock(toolbar, Dock.Top);
        content.Children.Add(toolbar);

        var status = Panel(prompt, "BatchToolTitleBackground");
        DockPanel.SetDock(status, Dock.Bottom);
        content.Children.Add(status);

        var sidebar = Panel(bars, "BatchToolSurface");
        sidebar.Width = 256;
        sidebar.Margin = new Thickness(0, 8, 8, 0);
        sidebar.HorizontalAlignment = HorizontalAlignment.Right;
        sidebar.VerticalAlignment = VerticalAlignment.Top;
        content.Children.Add(sidebar);

        outline.RenderTransform = cursorOffset;
        outline.SetResourceReference(Shape.StrokeProperty, "PrimaryBrush");
        canvas.Children.Add(outline);

        source = new HwndSource(new HwndSourceParameters("VTools Rebar Placement", bounds.Width, bounds.Height)
        {
            ParentWindow = owner,
            PositionX = bounds.X,
            PositionY = bounds.Y,
            WindowStyle = PopupWindow,
            ExtendedWindowStyle = TransparentToolWindow,
            UsesPerPixelOpacity = true,
            HwndSourceHook = PassThroughHitTest
        });

        try
        {
            source.RootVisual = root;
            timer = new DispatcherTimer(DispatcherPriority.Input, root.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(24)
            };
            timer.Tick += TrackCursor;
            timer.Start();
            ShowWindow(source.Handle, ShowWithoutActivation);
        }
        catch
        {
            source.Dispose();
            throw;
        }
    }

    public void Show(string message, IReadOnlyList<Bar> placedBars, Bar? activeBar = null, RebarDrawing? drawing = null)
    {
        prompt.Text = message;
        bars.Children.Clear();
        bars.Children.Add(new TextBlock
        {
            Text = Translate("Rebar_PlacementBars"),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(8, 4, 8, 4)
        });
        bars.Children.Add(BarRow(Translate("Rebar_PlacementBar"), "Ø", Translate("Rebar_PlacementStep"), "BatchToolTableHeader"));
        if (activeBar is not null)
            bars.Children.Add(BarRow(activeBar.Name, activeBar.Diameter, Translate("Rebar_PlacementPoint"), "PrimaryLightBrush"));
        foreach (Bar bar in placedBars.Take(4))
            bars.Children.Add(BarRow(bar.Name, bar.Diameter, Translate("Common_Completed"), "BatchToolTitleBackground"));

        outline.Data = drawing is null ? null : OutlineGeometry(drawing);
        TrackCursor(null, EventArgs.Empty);
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= TrackCursor;
        source.Dispose();
    }

    private void TrackCursor(object? sender, EventArgs e)
    {
        if (outline.Data is null || GetForegroundWindow() != owner || GetCursorPos(out NativePoint screen) == 0)
        {
            outline.Visibility = Visibility.Hidden;
            return;
        }

        Point point = canvas.PointFromScreen(new Point(screen.X, screen.Y));
        if (point.X < 0 || point.X >= canvas.ActualWidth || point.Y < 0 || point.Y >= canvas.ActualHeight)
        {
            outline.Visibility = Visibility.Hidden;
            return;
        }

        cursorOffset.X = point.X;
        cursorOffset.Y = point.Y;
        outline.Visibility = Visibility.Visible;
    }

    private static StreamGeometry OutlineGeometry(RebarDrawing drawing)
    {
        IReadOnlyList<DrawingPoint> Points(DrawingCurve curve) => curve.Samples ?? [curve.Start, curve.End];
        List<DrawingPoint> extent = drawing.Curves.SelectMany(Points).ToList();
        double span = Math.Max(extent.Max(point => point.X) - extent.Min(point => point.X),
                               extent.Max(point => point.Y) - extent.Min(point => point.Y));
        double scale = 104 / Math.Max(span, 0.001);
        Point Convert(DrawingPoint point) => new(point.X * scale, -point.Y * scale);

        var geometry = new StreamGeometry();
        using (StreamGeometryContext context = geometry.Open())
        {
            foreach (DrawingCurve curve in drawing.Curves)
            {
                IReadOnlyList<DrawingPoint> points = Points(curve);
                context.BeginFigure(Convert(points[0]), isFilled: false, isClosed: false);
                context.PolyLineTo(points.Skip(1).Select(Convert).ToList(), isStroked: true, isSmoothJoin: false);
            }
        }
        geometry.Freeze();
        return geometry;
    }

    private static void TextElementStyle(Grid root)
    {
        System.Windows.Documents.TextElement.SetFontFamily(root, new FontFamily("Segoe UI"));
        System.Windows.Documents.TextElement.SetFontSize(root, 13);
        root.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "PrimaryTextBrush");
    }

    private static Border Panel(UIElement child, string brush)
    {
        var border = new Border { Child = child, Padding = new Thickness(8, 4, 8, 4), BorderThickness = new Thickness(1) };
        border.SetResourceReference(Border.BorderBrushProperty, "BatchToolDivider");
        border.SetResourceReference(Border.BackgroundProperty, brush);
        return border;
    }

    private static Border BarRow(string bar, string diameter, string step, string brush)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        string[] fields = [bar, diameter, step];
        for (int index = 0; index < fields.Length; index++)
        {
            var field = new TextBlock
            {
                Text = fields[index], TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 4, 0)
            };
            Grid.SetColumn(field, index);
            row.Children.Add(field);
        }
        return Panel(row, brush);
    }

    private static IntPtr PassThroughHitTest(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmNcHitTest)
            return IntPtr.Zero;

        handled = true;
        return new IntPtr(-1);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetCursorPos(out NativePoint point);
}
