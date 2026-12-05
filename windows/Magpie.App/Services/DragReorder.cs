using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Magpie.Core.Settings;

namespace Magpie.App.Services;

/// <summary>
/// Design DR1: the ordered lists in Settings are moved with the mouse. An ItemsControl opts in by naming its two
/// one-step commands (<see cref="UpProperty"/> / <see cref="DownProperty"/> — the same ones its ↑ ↓ buttons use); a
/// drop runs the right one as many times as the row travelled, so every list keeps its own rules (fixed rows,
/// previews, "Apply" lighting up). The mouse is captured rather than an OLE drag started: nothing leaves the list.
/// A preview strip opts in with <see cref="RowsProperty"/> (the full list it previews) and <see cref="HorizontalProperty"/>.
/// </summary>
public static class DragReorder
{
    public static readonly DependencyProperty UpProperty = DependencyProperty.RegisterAttached("Up", typeof(ICommand), typeof(DragReorder), new PropertyMetadata(null, OnCommandChanged));
    public static readonly DependencyProperty DownProperty = DependencyProperty.RegisterAttached("Down", typeof(ICommand), typeof(DragReorder), new PropertyMetadata(null, OnCommandChanged));
    /// <summary>For a preview strip: the full list of rows (matched to the preview's items by their <c>Id</c>).</summary>
    public static readonly DependencyProperty RowsProperty = DependencyProperty.RegisterAttached("Rows", typeof(IList), typeof(DragReorder), new PropertyMetadata(null));
    public static readonly DependencyProperty HorizontalProperty = DependencyProperty.RegisterAttached("Horizontal", typeof(bool), typeof(DragReorder), new PropertyMetadata(false));
    private static readonly DependencyProperty HookedProperty = DependencyProperty.RegisterAttached("Hooked", typeof(bool), typeof(DragReorder), new PropertyMetadata(false));

    public static void SetUp(DependencyObject o, ICommand? v) => o.SetValue(UpProperty, v);
    public static ICommand? GetUp(DependencyObject o) => (ICommand?)o.GetValue(UpProperty);
    public static void SetDown(DependencyObject o, ICommand? v) => o.SetValue(DownProperty, v);
    public static ICommand? GetDown(DependencyObject o) => (ICommand?)o.GetValue(DownProperty);
    public static void SetRows(DependencyObject o, IList? v) => o.SetValue(RowsProperty, v);
    public static IList? GetRows(DependencyObject o) => (IList?)o.GetValue(RowsProperty);
    public static void SetHorizontal(DependencyObject o, bool v) => o.SetValue(HorizontalProperty, v);
    public static bool GetHorizontal(DependencyObject o) => (bool)o.GetValue(HorizontalProperty);

    /// <summary>The style in use. Settings sets it while it is open, so a choice shows in its own lists before Save.</summary>
    public static ReorderStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; StyleChanged?.Invoke(); }
    }
    private static ReorderStyle _style = ReorderStyle.Grip;
    public static event Action? StyleChanged;

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ItemsControl list || (bool)list.GetValue(HookedProperty)) return;
        list.SetValue(HookedProperty, true);
        list.PreviewMouseLeftButtonDown += OnDown;
        list.PreviewMouseMove += OnMove;
        list.PreviewMouseLeftButtonUp += OnUp;
        list.LostMouseCapture += (_, _) => Cancel();
        list.PreviewKeyDown += OnKey;
    }

    // ── one drag at a time ──

    private static ItemsControl? _list;
    private static FrameworkElement? _row;
    private static object? _item;
    private static Point _start;
    private static bool _dragging;
    private static int _gap = -1;
    private static LineAdorner? _line;
    private static DispatcherTimer? _scroll;
    private static Window? _window;

    private static bool IsPreview(ItemsControl list) => GetRows(list) != null;

    private static T? Up<T>(DependencyObject? from, DependencyObject stopAt) where T : DependencyObject
    {
        for (var d = from; d != null && d != stopAt; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is T hit) return hit;
        return null;
    }

    /// <summary>May a press on <paramref name="source"/> start moving its row, with the style in use?</summary>
    private static bool MayStart(ItemsControl list, DependencyObject source)
    {
        if (IsPreview(list)) return Reorder.PreviewDrag(Style);
        if (Up<DragGrip>(source, list) != null) return true;
        if (Style != ReorderStyle.WholeRow) return false;
        // The whole row is the handle, except the things in it that have a job of their own.
        return Up<ButtonBase>(source, list) == null && Up<TextBoxBase>(source, list) == null && Up<Selector>(source, list) == null && Up<RangeBase>(source, list) == null;
    }

    private static void OnDown(object sender, MouseButtonEventArgs e)
    {
        Cancel();
        if (sender is not ItemsControl list || e.OriginalSource is not DependencyObject source) return;
        if (list.ContainerFromElement(source) is not FrameworkElement row || !MayStart(list, source)) return;
        _list = list;
        _row = row;
        _item = list.ItemContainerGenerator.ItemFromContainer(row);
        _start = e.GetPosition(list);
        _dragging = false;
    }

    private static void OnMove(object sender, MouseEventArgs e)
    {
        if (_list == null || _row == null || !ReferenceEquals(sender, _list)) return;
        if (e.LeftButton != MouseButtonState.Pressed) { Cancel(); return; }
        var p = e.GetPosition(_list);
        if (!_dragging)
        {
            if (Math.Abs(p.X - _start.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(p.Y - _start.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            _dragging = true;
            _row.Opacity = 0.45;
            _list.CaptureMouse();
            if (AdornerLayer.GetAdornerLayer(_list) is { } layer) { _line = new LineAdorner(_list); layer.Add(_line); }
            _window = Window.GetWindow(_list);
            if (_window != null) _window.PreviewKeyDown += OnEscape;
            _scroll = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(40) };
            _scroll.Tick += (_, _) => AutoScroll();
            _scroll.Start();
        }
        Track(p);
        e.Handled = true;
    }

    /// <summary>Where each row sits along the list, and the gap the pointer is over.</summary>
    private static void Track(Point p)
    {
        if (_list == null) return;
        var horizontal = GetHorizontal(_list);
        if (horizontal) { TrackWrapped(p); return; }
        var middles = new List<double>();
        var edges = new List<(double Start, double End, double Cross, double CrossSize)>();
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement c || !c.IsVisible) { middles.Add(double.MaxValue); edges.Add((0, 0, 0, 0)); continue; }
            var o = c.TranslatePoint(new Point(0, 0), _list);
            if (horizontal) { middles.Add(o.X + c.ActualWidth / 2); edges.Add((o.X, o.X + c.ActualWidth, o.Y, c.ActualHeight)); }
            else { middles.Add(o.Y + c.ActualHeight / 2); edges.Add((o.Y, o.Y + c.ActualHeight, o.X, c.ActualWidth)); }
        }
        _gap = Reorder.Gap(middles, horizontal ? p.X : p.Y);
        if (_line == null || edges.Count == 0) return;
        var at = _gap < edges.Count ? edges[_gap].Start : edges[^1].End;
        var near = edges[Math.Min(_gap, edges.Count - 1)];
        _line.Show(horizontal, at, horizontal ? near.Cross : 0, horizontal ? near.CrossSize : _list.ActualWidth);
    }

    /// <summary>A strip of buttons that can wrap onto several lines: the line under the pointer first, then the gap along it.</summary>
    private static void TrackWrapped(Point p)
    {
        if (_list == null) return;
        var boxes = new List<(double Start, double End, double Top, double Bottom)?>();
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement c || !c.IsVisible) { boxes.Add(null); continue; }
            var o = c.TranslatePoint(new Point(0, 0), _list);
            boxes.Add((o.X, o.X + c.ActualWidth, o.Y, o.Y + c.ActualHeight));
        }
        _gap = Reorder.GapInWrap(boxes, p.X, p.Y);
        if (_line == null) return;
        var before = _gap > 0 ? boxes[_gap - 1] : null;
        var after = _gap < boxes.Count ? boxes[_gap] : null;
        // At a line break the same gap is the end of one line and the start of the next: draw it where the pointer is.
        if (after is { } a && (before is not { } b || a.Start > b.Start || p.Y >= a.Top)) _line.Show(true, a.Start, a.Top, a.Bottom - a.Top);
        else if (before is { } last) _line.Show(true, last.End, last.Top, last.Bottom - last.Top);
    }

    private static void AutoScroll()
    {
        if (_list == null || !_dragging || GetHorizontal(_list)) return;
        ScrollViewer? scroller = null;
        for (DependencyObject? d = _list; d != null; d = VisualTreeHelper.GetParent(d)) if (d is ScrollViewer s && s.ScrollableHeight > 0) { scroller = s; break; }
        if (scroller == null) return;
        var y = Mouse.GetPosition(scroller).Y;
        const double edge = 32, step = 14;
        if (y < edge) scroller.ScrollToVerticalOffset(scroller.VerticalOffset - step);
        else if (y > scroller.ViewportHeight - edge) scroller.ScrollToVerticalOffset(scroller.VerticalOffset + step);
        else return;
        Track(Mouse.GetPosition(_list));
    }

    private static void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (_list == null || !ReferenceEquals(sender, _list)) return;
        var (list, item, gap, dragged) = (_list, _item, _gap, _dragging);
        Cancel();
        if (!dragged || item == null || gap < 0) return;
        e.Handled = true;   // a drop is not a click on what was under the pointer
        Drop(list, item, gap);
    }

    private static void OnEscape(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !_dragging) return;
        Cancel();
        e.Handled = true;
    }

    private static void Cancel()
    {
        if (_row != null) _row.Opacity = 1;
        if (_line != null && _list != null) AdornerLayer.GetAdornerLayer(_list)?.Remove(_line);
        _scroll?.Stop();
        if (_window != null) _window.PreviewKeyDown -= OnEscape;
        var list = _list;
        (_list, _row, _item, _line, _scroll, _window, _dragging, _gap) = (null, null, null, null, null, null, false, -1);
        if (list is { IsMouseCaptured: true }) list.ReleaseMouseCapture();
    }

    private static string? IdOf(object? o) => o?.GetType().GetProperty("Id")?.GetValue(o) as string;

    private static object? RowFor(IList rows, object? shown)
    {
        var id = IdOf(shown);
        return id == null ? null : rows.Cast<object>().FirstOrDefault(r => IdOf(r) == id);
    }

    /// <summary>Moves <paramref name="item"/> to the gap it was dropped in, one step at a time through the list's own commands.</summary>
    private static void Drop(ItemsControl list, object item, int gap)
    {
        IList? rows;
        object? row;
        int to;
        if (GetRows(list) is { } full)
        {
            // A preview strip: it shows only some rows, so the place is "just before the one shown here".
            rows = full;
            row = RowFor(full, item);
            if (row == null) return;
            var shown = list.Items.Cast<object>().ToList();
            int? Index(object? o) { var r = RowFor(full, o); return r == null ? null : full.IndexOf(r); }
            var before = gap < shown.Count ? Index(shown[gap]) : null;
            var after = gap >= shown.Count && shown.Count > 0 ? Index(shown[^1]) : null;
            if (before == null && after == null) return;
            to = Reorder.IndexBesideShown(full.IndexOf(row), before, after, full.Count);
        }
        else
        {
            rows = list.ItemsSource as IList ?? list.Items;
            row = item;
            to = Reorder.IndexAfterDrop(rows.IndexOf(row), gap, rows.Count);
        }
        MoveTo(list, rows, row, to);
    }

    private static void MoveTo(ItemsControl list, IList rows, object row, int to)
    {
        var (up, down) = (GetUp(list), GetDown(list));
        for (var guard = rows.Count + 1; guard > 0; guard--)
        {
            var at = rows.IndexOf(row);
            var steps = Reorder.Steps(at, to);
            if (at < 0 || steps == 0) break;
            var command = steps < 0 ? up : down;
            if (command == null || !command.CanExecute(row)) break;
            command.Execute(row);
            if (rows.IndexOf(row) == at) break;   // a fixed row: the list refused the step
        }
    }

    /// <summary>Alt+↑ / Alt+↓ on a row moves it one step, with every style.</summary>
    private static void OnKey(object sender, KeyEventArgs e)
    {
        if (sender is not ItemsControl list || IsPreview(list) || Keyboard.Modifiers != ModifierKeys.Alt) return;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is not (Key.Up or Key.Down) || Keyboard.FocusedElement is not DependencyObject focused) return;
        if (list.ContainerFromElement(focused) is not FrameworkElement container) return;
        var item = list.ItemContainerGenerator.ItemFromContainer(container);
        var command = key == Key.Up ? GetUp(list) : GetDown(list);
        if (item == null || command == null || !command.CanExecute(item)) return;
        command.Execute(item);
        e.Handled = true;
        // The row was taken out and put back: give the keyboard back to it.
        list.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (list.ItemContainerGenerator.ContainerFromItem(item) is not FrameworkElement moved) return;
            if (FindGrip(moved) is { IsVisible: true } grip) grip.Focus();
            else moved.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        });
    }

    private static DragGrip? FindGrip(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is DragGrip g) return g;
            if (FindGrip(child) is { } deeper) return deeper;
        }
        return null;
    }

    /// <summary>The blue line that shows where the row will land.</summary>
    private sealed class LineAdorner : Adorner
    {
        private bool _horizontal;
        private double _at, _cross, _size;
        private static readonly Brush Blue = Frozen(Color.FromRgb(0x25, 0x63, 0xEB));
        private static readonly Brush Halo = Frozen(Color.FromArgb(0x55, 0x25, 0x63, 0xEB));
        private static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public LineAdorner(UIElement list) : base(list) => IsHitTestVisible = false;

        public void Show(bool horizontal, double at, double cross, double size)
        {
            (_horizontal, _at, _cross, _size) = (horizontal, at, cross, size);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (_size <= 0) return;
            var rect = _horizontal ? new Rect(_at - 1.5, _cross, 3, _size) : new Rect(_cross, _at - 1.5, _size, 3);
            var halo = rect;
            halo.Inflate(2, 2);
            dc.DrawRoundedRectangle(Halo, null, halo, 3, 3);
            dc.DrawRoundedRectangle(Blue, null, rect, 1.5, 1.5);
        }
    }
}

/// <summary>Design DR1: the grip at the left of a row — six dots; press and drag, or focus it and use Alt+↑ / Alt+↓.</summary>
public sealed class DragGrip : Border
{
    public DragGrip()
    {
        Width = 16;
        Height = 22;
        Background = Brushes.Transparent;   // the whole box is the handle, not only the dots
        Cursor = Cursors.SizeAll;
        Focusable = true;
        FocusVisualStyle = null;
        ToolTip = Reorder.GripTip;
        VerticalAlignment = VerticalAlignment.Center;
        System.Windows.Automation.AutomationProperties.SetName(this, "Move this row");
        var dots = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0h3v3h-3z M6,0h3v3h-3z M0,6h3v3h-3z M6,6h3v3h-3z M0,12h3v3h-3z M6,12h3v3h-3z"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.75 };
        dots.SetResourceReference(Shape.FillProperty, "Brush.Text.Secondary");
        Child = dots;
        GotKeyboardFocus += (_, _) => dots.Opacity = 1;
        LostKeyboardFocus += (_, _) => dots.Opacity = 0.75;
        Loaded += (_, _) => { DragReorder.StyleChanged += Follow; Follow(); };
        Unloaded += (_, _) => DragReorder.StyleChanged -= Follow;
    }

    private void Follow() => Visibility = Reorder.ShowsGrip(DragReorder.Style) ? Visibility.Visible : Visibility.Collapsed;
}
