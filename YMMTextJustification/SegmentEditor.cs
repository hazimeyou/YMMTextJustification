using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Views.Converters;

namespace YMMTextJustification;

internal sealed class SegmentEditorAttribute : PropertyEditorAttribute2
{
    public override FrameworkElement Create() => new SegmentEditorButton();

    public override void SetBindings(FrameworkElement control, ItemProperty[] itemProperties)
    {
        var button = (SegmentEditorButton)control;
        ClearBindings(button);
        if (itemProperties.Length != 1 || itemProperties[0].PropertyOwner is not TextJustificationShapeParameter parameter) return;
        button.Parameter = parameter;
        button.SetBinding(SegmentEditorButton.ValueProperty, ItemPropertiesBinding.Create2(itemProperties));
        button.IsEnabled = true;
    }

    public override void ClearBindings(FrameworkElement control)
    {
        var button = (SegmentEditorButton)control;
        button.IsEnabled = false;
        button.Parameter = null;
        BindingOperations.ClearBinding(button, SegmentEditorButton.ValueProperty);
    }
}

internal sealed class SegmentEditorButton : Button, IPropertyEditorControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string),
        typeof(SegmentEditorButton), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public event EventHandler? BeginEdit;
    public event EventHandler? EndEdit;
    internal TextJustificationShapeParameter? Parameter { get; set; }

    public SegmentEditorButton()
    {
        Content = "配置エディターを開く";
        IsEnabled = false;
        Click += (_, _) => Open();
    }

    private void Open()
    {
        if (Parameter is not { } parameter) return;
        var original = parameter.SegmentData;
        var text = parameter.Text;
        var originalWidth = parameter.Width.GetFirstValue();
        try
        {
            var window = new SegmentEditorWindow(parameter) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() != true || window.Result is not { } result) return;
            if (Parameter != parameter || parameter.Text != text || parameter.SegmentData != original || parameter.Width.GetFirstValue() != originalWidth)
                throw new InvalidOperationException("編集中に元のテキストまたはグループが変更されました。");
            if (result == original && window.ResultWidth == originalWidth) return;
            BeginEdit?.Invoke(this, EventArgs.Empty);
            try
            {
                SetCurrentValue(ValueProperty, result);
                BindingOperations.GetBindingExpressionBase(this, ValueProperty)?.UpdateSource();
                if (parameter.SegmentData != result)
                    throw new InvalidOperationException("編集内容をアイテムに反映できませんでした。");
                if (window.ResultWidth != originalWidth) parameter.Width.SetFirstValue(window.ResultWidth);
            }
            finally { EndEdit?.Invoke(this, EventArgs.Empty); }
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or System.Text.Json.JsonException or InvalidOperationException or NotSupportedException)
        {
            MessageBox.Show(ex.Message, "文字グループ", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

internal sealed class SegmentEditorWindow : Window
{
    private readonly TextJustificationShapeParameter parameter;
    private readonly Canvas canvas = new() { Background = Brushes.Black, ClipToBounds = true };
    private readonly ListBox groups = new();
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox[] fields = Enumerable.Range(0, 6).Select(_ => new TextBox()).ToArray();
    private readonly TextBox cut = new() { Text = "1", Width = 55 };
    private readonly Stack<(SegmentLayout Layout, double Width)> undo = new();
    private readonly SegmentLayout initial;
    private SegmentLayout draft;
    private (int Index, GestureKind Kind, Point Start, Point Origin, TextSegment Original, SegmentLayout Before, double Width)? drag;
    private PreviewFrame? frame;
    private double draftWidth;
    private readonly double initialWidth;
    private readonly TextBox widthInput = new();
    private readonly System.Diagnostics.Stopwatch dragClock = System.Diagnostics.Stopwatch.StartNew();
    private bool refreshing;
    private int fieldIndex = -1;
    private double Zoom => frame?.Zoom ?? .75;
    public string? Result { get; private set; }
    public double ResultWidth => draftWidth;

    public SegmentEditorWindow(TextJustificationShapeParameter parameter)
    {
        this.parameter = parameter;
        initial = draft = SegmentLayout.Read(parameter.SegmentData, parameter.Text);
        initialWidth = draftWidth = parameter.Width.GetFirstValue();
        Title = "文字グループの配置";
        Width = 950;
        Height = 610;
        MinWidth = 650;
        MinHeight = 450;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(12) };
        Content = root;
        var bottom = new StackPanel();
        DockPanel.SetDock(bottom, Dock.Bottom);
        root.Children.Add(bottom);
        bottom.Children.Add(status);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        bottom.Children.Add(actions);
        actions.Children.Add(Button("元に戻す", () =>
        {
            if (undo.TryPop(out var previous)) { draft = previous.Layout; draftWidth = previous.Width; Refresh(Selected); }
        }));
        var cancel = Button("キャンセル", () => DialogResult = false);
        cancel.IsCancel = true;
        actions.Children.Add(cancel);
        actions.Children.Add(Button("確定", () =>
        {
            if (Selected >= 0) ApplyFields();
            if (parameter.Mode == YMMTextJustification.Layout.Mode.FixedWidth)
            {
                double width = double.Parse(widthInput.Text, CultureInfo.CurrentCulture);
                if (!double.IsFinite(width) || width < 0 || width > 10000) throw new ArgumentException("幅は 0～10000 px を指定してください。");
                draftWidth = width;
            }
            Result = draft.Groups.SequenceEqual(initial.Groups) && draftWidth == initialWidth ? null : draft.Save();
            DialogResult = true;
        }));

        var side = new StackPanel { Width = 250, Margin = new Thickness(0, 0, 10, 0) };
        var sideScroll = new ScrollViewer { Content = side, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(sideScroll, Dock.Left);
        root.Children.Add(sideScroll);
        side.Children.Add(new TextBlock { Text = "指定幅 (px) — 固定幅モードで編集" });
        widthInput.Uid = "TargetWidth";
        widthInput.Text = draftWidth.ToString("G17", CultureInfo.CurrentCulture);
        widthInput.IsEnabled = parameter.Mode == YMMTextJustification.Layout.Mode.FixedWidth;
        side.Children.Add(widthInput);
        side.Children.Add(Button("指定幅を反映", () =>
        {
            double value = double.Parse(widthInput.Text, CultureInfo.CurrentCulture);
            if (!double.IsFinite(value) || value < 0 || value > 10000)
                throw new ArgumentException("幅は 0～10000 px を指定してください。");
            if (parameter.Mode != YMMTextJustification.Layout.Mode.FixedWidth || value == draftWidth) return;
            undo.Push((draft, draftWidth));
            draftWidth = value;
            Refresh(Selected);
        }));
        side.Children.Add(new TextBlock { Text = "グループ" });
        groups.Height = 125;
        side.Children.Add(groups);
        groups.SelectionChanged += (_, _) =>
        {
            if (refreshing) return;
            int requested = groups.SelectedIndex;
            try
            {
                refreshing = true;
                groups.SelectedIndex = fieldIndex;
                if (fieldIndex >= 0) ApplyFields();
                groups.SelectedIndex = Math.Clamp(requested, -1, draft.Groups.Length - 1);
            }
            catch (Exception error) when (error is ArgumentException or FormatException or OverflowException)
            {
                groups.SelectedIndex = fieldIndex;
                status.Text = error.Message;
                return;
            }
            finally { refreshing = false; }
            LoadFields();
            Draw();
        };
        var split = new WrapPanel();
        side.Children.Add(split);
        split.Children.Add(cut);
        split.Children.Add(Button("文字目の後で分割", Split));
        side.Children.Add(Button("1文字ずつに分割", () => Edit(draft.SplitCharacters(RequireSelection()))));
        side.Children.Add(Button("次のグループと結合", () => Edit(draft.MergeNext(RequireSelection()))));

        string[] labels = ["X 補正", "Y 補正", "回転 (°)", "横倍率 (1 = 等倍)", "縦倍率 (1 = 等倍)", "個別色 (#AARRGGBB)"];
        for (int i = 0; i < fields.Length; i++)
        {
            fields[i].Uid = new[] { "OffsetX", "OffsetY", "Angle", "ScaleX", "ScaleY", "Color" }[i];
            var row = new DockPanel { Margin = new Thickness(2) };
            var label = new TextBlock { Text = labels[i], Width = 145 };
            DockPanel.SetDock(label, Dock.Left);
            row.Children.Add(label);
            row.Children.Add(fields[i]);
            side.Children.Add(row);
        }
        side.Children.Add(Button("数値と色を反映", ApplyFields));
        side.Children.Add(Button("位置と変形をリセット", () =>
        {
            int i = RequireSelection();
            Replace(i, draft.Groups[i].ResetPosition());
        }));
        side.Children.Add(Button("全グループを自動配置に戻す", () =>
            Edit(draft with { Groups = draft.Groups.Select(g => g.ResetPosition()).ToArray() })));

        root.Children.Add(new ScrollViewer { Content = canvas, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        canvas.Focusable = true;
        canvas.KeyDown += OnKeyDown;
        canvas.MouseMove += DragMove;
        canvas.MouseLeftButtonUp += (_, _) => FinishDrag();
        canvas.LostMouseCapture += (_, _) => FinishDrag();
        Refresh(0);
        status.Text = "ドラッグで移動、丸で回転、四角で拡縮。Shift で縦横比を固定。矢印で移動、Ctrl+Z で取り消し。色の空欄は全体色に従います。";
    }

    private int Selected => groups.SelectedIndex;
    private int RequireSelection() => Selected >= 0 ? Selected : throw new ArgumentException("グループを選択してください。");
    private string TextOf(TextSegment group) => draft.Text.Substring(group.Start, group.Length);

    private Button Button(string label, Action action)
    {
        var button = new Button { Content = label, Padding = new Thickness(7, 3, 7, 3), Margin = new Thickness(2) };
        button.Click += (_, _) =>
        {
            try
            {
                status.Text = "";
                if (label is not ("キャンセル" or "元に戻す" or "数値と色を反映") && Selected >= 0)
                    ApplyFields();
                action();
            }
            catch (Exception e) when (e is ArgumentException or FormatException or OverflowException) { status.Text = e.Message; }
        };
        return button;
    }

    private void Split()
    {
        int i = RequireSelection();
        var offsets = StringInfo.ParseCombiningCharacters(TextOf(draft.Groups[i]));
        if (!int.TryParse(cut.Text, out int index) || index <= 0 || index >= offsets.Length)
            throw new ArgumentException("グループの途中にある文字番号を入力してください。");
        Edit(draft.Split(i, offsets[index]));
    }

    private void ApplyFields()
    {
        int i = RequireSelection();
        double Number(int field) => double.Parse(fields[field].Text, CultureInfo.CurrentCulture);
        uint? color = null;
        if (!string.IsNullOrWhiteSpace(fields[5].Text))
        {
            string hex = fields[5].Text.Trim().TrimStart('#');
            if (hex.Length is not (6 or 8) || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint parsed))
                throw new FormatException("色は #RRGGBB または #AARRGGBB で入力してください。");
            color = hex.Length == 6 ? parsed | 0xff000000 : parsed;
        }
        var next = draft.Groups[i] with { X = Number(0), Y = Number(1), Rotation = Number(2),
            ScaleX = Number(3), ScaleY = Number(4), Color = color };
        if (!next.IsValid) throw new ArgumentException("座標は ±100000、回転は ±3600°、倍率は 0.01～20 の有限値を指定してください。");
        double width = draftWidth;
        if (parameter.Mode == YMMTextJustification.Layout.Mode.FixedWidth)
        {
            width = double.Parse(widthInput.Text, CultureInfo.CurrentCulture);
            if (!double.IsFinite(width) || width < 0 || width > 10000)
                throw new ArgumentException("幅は 0～10000 px を指定してください。");
        }
        if (next == draft.Groups[i] && width == draftWidth) return;
        undo.Push((draft, draftWidth));
        var copy = (TextSegment[])draft.Groups.Clone();
        copy[i] = next;
        draft = draft with { Groups = copy };
        draftWidth = width;
        if (!refreshing) Refresh(Selected);
    }

    private void Replace(int index, TextSegment next)
    {
        if (next == draft.Groups[index]) return;
        var copy = (TextSegment[])draft.Groups.Clone();
        copy[index] = next;
        Edit(draft with { Groups = copy });
    }

    private void Edit(SegmentLayout next)
    {
        if (draft.Groups.SequenceEqual(next.Groups)) return;
        undo.Push((draft, draftWidth));
        draft = next;
        if (!refreshing) Refresh(Selected);
    }

    private void Refresh(int selection)
    {
        refreshing = true;
        groups.ItemsSource = draft.Groups.Select(TextOf).ToArray();
        groups.SelectedIndex = Math.Min(Math.Max(0, selection), draft.Groups.Length - 1);
        refreshing = false;
        widthInput.Text = draftWidth.ToString("G17", CultureInfo.CurrentCulture);
        LoadFields();
        Draw();
    }

    private void LoadFields()
    {
        fieldIndex = Selected;
        if (Selected < 0)
        {
            foreach (var field in fields) field.Text = "";
            return;
        }
        var g = draft.Groups[Selected];
        double[] numbers = [g.X, g.Y, g.Rotation, g.ScaleX, g.ScaleY];
        for (int i = 0; i < numbers.Length; i++) fields[i].Text = numbers[i].ToString("G17", CultureInfo.CurrentCulture);
        fields[5].Text = g.Color is uint color ? $"#{color:X8}" : "";
    }


    private void Draw()
    {
        try
        {
            double size = parameter.FontSize.GetFirstValue();
            var geometry = TextJustificationShapeSource.Preview(parameter, draft, (float)size, draftWidth);
            var nextFrame = LayoutPreview.Render(parameter, draft, draftWidth, drag is null ? null : frame);
            frame = nextFrame;
            canvas.Children.Clear();
            canvas.Width = frame.Image.PixelWidth;
            canvas.Height = frame.Image.PixelHeight;
            canvas.Children.Add(new Image { Source = frame.Image, IsHitTestVisible = false });
            var selectedHandles = new List<Action>();
            for (int i = 0; i < draft.Groups.Length; i++)
            {
                var group = draft.Groups[i];
                var item = geometry[i];
                var origin = new Point(frame.Left + (item.Origin.X + group.X) * Zoom,
                    frame.Top + (item.Origin.Y + group.Y) * Zoom);
                var matrix = new Matrix(group.ScaleX, 0, 0, group.ScaleY, 0, 0);
                matrix.Rotate(group.Rotation);
                var box = new Border
                {
                    Width = Math.Max(8, item.Width * Zoom), Height = Math.Max(8, item.Height * Zoom),
                    Background = Brushes.Transparent, BorderBrush = i == Selected ? Brushes.DodgerBlue : Brushes.Transparent,
                    BorderThickness = new Thickness(1), RenderTransform = new MatrixTransform(matrix)
                };
                Canvas.SetLeft(box, origin.X);
                Canvas.SetTop(box, origin.Y);
                int index = i;
                box.MouseLeftButtonDown += (_, e) => BeginDrag(index, GestureKind.Move, e, origin);
                canvas.Children.Add(box);
                if (i != Selected) continue;
                selectedHandles.Add(() => AddHandle(index, GestureKind.Rotate, origin + (Vector)matrix.Transform(new Point(box.Width / 2, -24)), origin));
                selectedHandles.Add(() => AddHandle(index, GestureKind.Scale, origin + (Vector)matrix.Transform(new Point(box.Width, box.Height)), origin));
                selectedHandles.Add(() => AddHandle(index, GestureKind.ScaleX, origin + (Vector)matrix.Transform(new Point(box.Width, box.Height / 2)), origin));
                selectedHandles.Add(() => AddHandle(index, GestureKind.ScaleY, origin + (Vector)matrix.Transform(new Point(box.Width / 2, box.Height)), origin));
            }
            foreach (var addHandle in selectedHandles) addHandle();
            if (parameter.Mode == YMMTextJustification.Layout.Mode.FixedWidth)
            {
                double x = frame.Left + draftWidth * Zoom;
                canvas.Children.Add(new System.Windows.Shapes.Line
                {
                    X1 = x, X2 = x, Y1 = 0, Y2 = canvas.Height, Stroke = Brushes.Gray, IsHitTestVisible = false
                });
                AddHandle(-1, GestureKind.Width, new Point(x, 24), new Point(frame.Left, frame.Top));
            }
        }
        catch (Exception e) when (e is ArgumentException or FormatException or System.Text.Json.JsonException or
            NotSupportedException or SharpGen.Runtime.SharpGenException)
        {
            status.Text = $"プレビューを表示できません。{e.Message}";
        }
    }

    private void AddHandle(int index, GestureKind kind, Point point, Point origin)
    {
        FrameworkElement handle = kind == GestureKind.Rotate ?
            new System.Windows.Shapes.Ellipse { Fill = Brushes.Gold, Stroke = Brushes.Black } :
            new System.Windows.Shapes.Rectangle { Fill = kind == GestureKind.Width ? Brushes.Orange : Brushes.White, Stroke = Brushes.Black };
        handle.Width = handle.Height = 14;
        handle.ToolTip = kind switch { GestureKind.Rotate => "回転", GestureKind.Width => "指定幅",
            GestureKind.ScaleX => "横倍率", GestureKind.ScaleY => "縦倍率", _ => "縦横倍率 (Shift で比率固定)" };
        handle.Uid = kind.ToString();
        Canvas.SetLeft(handle, point.X - 7);
        Canvas.SetTop(handle, point.Y - 7);
        handle.MouseLeftButtonDown += (_, e) => BeginDrag(index, kind, e, origin);
        canvas.Children.Add(handle);
    }

    private void BeginDrag(int index, GestureKind kind, MouseButtonEventArgs e, Point origin)
    {
        try
        {
            if (Selected >= 0) ApplyFields();
        }
        catch (Exception error) when (error is ArgumentException or FormatException or OverflowException)
        {
            status.Text = error.Message;
            e.Handled = true;
            return;
        }
        BeginGesture(index, kind, e.GetPosition(canvas), origin);
        e.Handled = true;
    }

    internal void BeginGesture(int index, GestureKind kind, Point start, Point origin)
    {
        if (drag is not null) FinishDrag();
        if (index >= 0)
        {
            refreshing = true;
            groups.SelectedIndex = index;
            refreshing = false;
            LoadFields();
        }
        var original = index >= 0 ? draft.Groups[index] : new TextSegment(0, 1);
        drag = (index, kind, start, origin, original, draft, draftWidth);
        canvas.Focus();
        canvas.CaptureMouse();
        Draw();
    }

    private void DragMove(object sender, MouseEventArgs e)
    {
        if (drag is not { } active || e.LeftButton != MouseButtonState.Pressed) return;
        UpdateDrag(e.GetPosition(canvas), Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
    }

    internal void UpdateDrag(Point current, bool lockRatio)
    {
        if (drag is not { } active) return;
        if (active.Kind == GestureKind.Width)
        {
            draftWidth = Math.Clamp(active.Width + (current.X - active.Start.X) / Zoom, 0, 10000);
            widthInput.Text = draftWidth.ToString("G17", CultureInfo.CurrentCulture);
        }
        else
        {
            var changed = EditorGesture.Apply(active.Original, active.Kind, active.Start, current,
                active.Origin, Zoom, active.Original.Rotation, lockRatio);
            var copy = (TextSegment[])draft.Groups.Clone();
            copy[active.Index] = changed;
            draft = draft with { Groups = copy };
            LoadFields();
        }
        if (dragClock.ElapsedMilliseconds >= 40) { Draw(); dragClock.Restart(); }
    }

    internal void FinishDrag()
    {
        if (drag is not { } active) return;
        drag = null;
        canvas.ReleaseMouseCapture();
        if (!draft.Groups.SequenceEqual(active.Before.Groups) || draftWidth != active.Width)
            undo.Push((active.Before, active.Width));
        Draw();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && drag is { } active)
        {
            draft = active.Before;
            draftWidth = active.Width;
            drag = null;
            canvas.ReleaseMouseCapture();
            Refresh(Selected);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            if (undo.TryPop(out var state)) { draft = state.Layout; draftWidth = state.Width; Refresh(Selected); }
            e.Handled = true;
            return;
        }
        if (Selected < 0) return;
        double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
        var group = draft.Groups[Selected];
        var next = e.Key switch
        {
            Key.Left => group with { X = Math.Max(-100000, group.X - step) },
            Key.Right => group with { X = Math.Min(100000, group.X + step) },
            Key.Up => group with { Y = Math.Max(-100000, group.Y - step) },
            Key.Down => group with { Y = Math.Min(100000, group.Y + step) },
            _ => group
        };
        if (next != group) { Replace(Selected, next); e.Handled = true; }
    }
}
