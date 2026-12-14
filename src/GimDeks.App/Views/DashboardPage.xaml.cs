using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using GimDeks.App.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GimDeks.App.Views;

public partial class DashboardPage : UserControl
{
    private Border? _dragBorder;
    private Point _dragStart;
    private bool _dragging;
    private GhostAdorner? _ghost;
    private Rect _ghostRect;

    public DashboardPage()
    {
        InitializeComponent();
    }

    private void DashboardPage_OnLoaded(object sender, RoutedEventArgs e) => ApplySavedOrder();

    private static bool IsWidgetBorder(DependencyObject? element) =>
        element is Border { Tag: string tag } && tag.StartsWith("widget:", StringComparison.Ordinal);

    private static Border? FindWidgetBorder(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (IsWidgetBorder(current))
            {
                return (Border)current;
            }
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private List<Border> WidgetBorders()
    {
        var panel = FindWidgetPanel();
        return panel is null
            ? new List<Border>()
            : panel.Children.OfType<Border>().Where(b => IsWidgetBorder(b)).ToList();
    }

    private Panel? FindWidgetPanel()
    {
        foreach (var border in WidgetBordersInTree(this))
        {
            if (border.Parent is Panel panel)
            {
                return panel;
            }
        }
        return null;
    }

    private static IEnumerable<Border> WidgetBordersInTree(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (IsWidgetBorder(child))
            {
                yield return (Border)child;
            }
            foreach (var nested in WidgetBordersInTree(child))
            {
                yield return nested;
            }
        }
    }

    private void ApplySavedOrder()
    {
        var settings = App.Services.GetRequiredService<AppSettingsService>().Load();
        var order = settings.DashboardWidgetOrder ?? "";
        if (string.IsNullOrWhiteSpace(order))
        {
            return;
        }
        var keys = order.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        ReorderWidgets(keys);
    }

    private void ReorderWidgets(IReadOnlyList<string> desiredKeys)
    {
        var panel = FindWidgetPanel();
        if (panel is null)
        {
            return;
        }
        var widgets = WidgetBorders();
        if (widgets.Count < 2)
        {
            return;
        }
        var firstIndex = panel.Children.IndexOf(widgets[0]);
        var sorted = widgets
            .Select((border, index) => (Border: border, Index: index, Key: ((string)border.Tag)["widget:".Length..]))
            .OrderBy(item =>
            {
                var position = ((List<string>)desiredKeys).IndexOf(item.Key);
                return position < 0 ? int.MaxValue - item.Index : position;
            })
            .Select(item => item.Border)
            .ToList();
        foreach (var widget in widgets)
        {
            panel.Children.Remove(widget);
        }
        for (var i = 0; i < sorted.Count; i++)
        {
            panel.Children.Insert(firstIndex + i, sorted[i]);
        }
    }

    private void SaveOrder()
    {
        var keys = WidgetBorders().Select(b => ((string)b.Tag)["widget:".Length..]);
        var settingsService = App.Services.GetRequiredService<AppSettingsService>();
        var settings = settingsService.Load();
        settings.DashboardWidgetOrder = string.Join(",", keys);
        settingsService.Save(settings);
    }

    private void WidgetTitle_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragBorder = FindWidgetBorder(e.OriginalSource as DependencyObject);
        _dragStart = e.GetPosition(this);
        _dragging = false;
    }

    private void Widget_OnPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragBorder is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }
        var position = e.GetPosition(this);
        if (!_dragging)
        {
            if (Math.Abs(position.X - _dragStart.X) < 6 && Math.Abs(position.Y - _dragStart.Y) < 6)
            {
                return;
            }
            _dragging = true;
            _dragBorder.Opacity = 0.55;
            _dragBorder.CaptureMouse();
            _ghostRect = new Rect(position.X - _dragBorder.ActualWidth / 2, position.Y - 12, _dragBorder.ActualWidth, _dragBorder.ActualHeight);
            var layer = AdornerLayer.GetAdornerLayer(this);
            if (layer is not null)
            {
                _ghost = new GhostAdorner(this, _ghostRect);
                layer.Add(_ghost);
            }
        }
        _ghostRect = new Rect(position.X - _dragBorder.ActualWidth / 2, position.Y - 12, _dragBorder.ActualWidth, _dragBorder.ActualHeight);
        if (_ghost is not null)
        {
            _ghost.Rect = _ghostRect;
            _ghost.InvalidateVisual();
        }
    }

    private void Widget_OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragBorder is null)
        {
            return;
        }
        try
        {
            if (_dragging)
            {
                var dragged = _dragBorder;
                var position = e.GetPosition(this);
                Border? target = null;
                var targetTop = 0.0;
                var bestDistance = double.MaxValue;
                foreach (var candidate in WidgetBorders().Where(b => !ReferenceEquals(b, dragged)))
                {
                    var top = candidate.TransformToAncestor(this).Transform(new Point(0, 0)).Y;
                    var distance = Math.Abs(position.Y - (top + candidate.ActualHeight / 2));
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        target = candidate;
                        targetTop = top;
                    }
                }
                if (target is not null)
                {
                    var widgets = WidgetBorders();
                    widgets.Remove(dragged);
                    var targetIndex = widgets.IndexOf(target);
                    var after = position.Y > targetTop + target.ActualHeight / 2;
                    widgets.Insert(after ? targetIndex + 1 : targetIndex, dragged);
                    var keys = widgets.Select(b => ((string)b.Tag)["widget:".Length..]).ToList();
                    ReorderWidgets(keys);
                    SaveOrder();
                }
            }
        }
        finally
        {
            if (_ghost is not null)
            {
                AdornerLayer.GetAdornerLayer(this)?.Remove(_ghost);
                _ghost = null;
            }
            if (_dragBorder is not null)
            {
                _dragBorder.Opacity = 1;
                if (_dragBorder.IsMouseCaptured)
                {
                    _dragBorder.ReleaseMouseCapture();
                }
            }
            _dragBorder = null;
            _dragging = false;
        }
    }

    private sealed class GhostAdorner : Adorner
    {
        public GhostAdorner(UIElement adorned, Rect rect) : base(adorned)
        {
            Rect = rect;
            IsHitTestVisible = false;
        }

        public Rect Rect { get; set; }

        protected override void OnRender(DrawingContext context)
        {
            var brush = new SolidColorBrush(Color.FromRgb(0x14, 0x3A, 0x34)) { Opacity = 0.55 };
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(0x2E, 0xE6, 0xC5)), 1.5);
            context.DrawRoundedRectangle(brush, pen, Rect, 10, 10);
        }
    }
}
