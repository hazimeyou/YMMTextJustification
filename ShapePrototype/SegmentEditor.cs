using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Views.Converters;

namespace JustificationShape;

internal sealed class SegmentEditorAttribute : PropertyEditorAttribute2
{
    public override FrameworkElement Create() => new SegmentEditorButton();

    public override void SetBindings(FrameworkElement control, ItemProperty[] itemProperties)
    {
        var button = (SegmentEditorButton)control;
        ClearBindings(button);
        if (itemProperties.Length != 1 || itemProperties[0].PropertyOwner is not JustificationParameter parameter) return;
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
    internal JustificationParameter? Parameter { get; set; }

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
        try
        {
            var window = new SegmentEditorWindow(parameter) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() != true || window.Result is not { } result) return;
            if (Parameter != parameter || parameter.Text != text || parameter.SegmentData != original)
                throw new InvalidOperationException("編集中に元のテキストまたはグループが変更されました。");
            if (result == original) return;
            BeginEdit?.Invoke(this, EventArgs.Empty);
            try
            {
                SetCurrentValue(ValueProperty, result);
                BindingOperations.GetBindingExpressionBase(this, ValueProperty)?.UpdateSource();
                if (parameter.SegmentData != result)
                    throw new InvalidOperationException("編集内容をアイテムに反映できませんでした。");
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
    private readonly JustificationParameter parameter;
    private readonly Canvas canvas = new() { Background = Brushes.Black, ClipToBounds = true };
    private readonly ListBox groups = new();
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox[] fields = Enumerable.Range(0, 6).Select(_ => new TextBox()).ToArray();
    private readonly TextBox cut = new() { Text = "1", Width = 55 };
    private readonly Stack<SegmentLayout> undo = new();
    private readonly SegmentLayout initial;
    private SegmentLayout draft;
    private (int Index, Point Start, TextSegment Original)? drag;
    private bool refreshing;
    private const double Origin = 160;
    private const double Zoom = .75;
    public string? Result { get; private set; }

    public SegmentEditorWindow(JustificationParameter parameter)
    {
        this.parameter = parameter;
        initial = draft = SegmentLayout.Read(parameter.SegmentData, parameter.Text);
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
            if (undo.TryPop(out var previous)) { draft = previous; Refresh(Selected); }
        }));
        var cancel = Button("キャンセル", () => DialogResult = false);
        cancel.IsCancel = true;
        actions.Children.Add(cancel);
        actions.Children.Add(Button("確定", () =>
        {
            if (Selected >= 0) ApplyFields();
            Result = draft.Groups.SequenceEqual(initial.Groups) ? null : draft.Save();
            DialogResult = true;
        }));

        var side = new StackPanel { Width = 250, Margin = new Thickness(0, 0, 10, 0) };
        DockPanel.SetDock(side, Dock.Left);
        root.Children.Add(side);
        side.Children.Add(new TextBlock { Text = "グループ" });
        groups.Height = 125;
        side.Children.Add(groups);
        groups.SelectionChanged += (_, _) =>
        {
            if (refreshing) return;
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
        canvas.MouseMove += DragMove;
        canvas.MouseLeftButtonUp += (_, _) => FinishDrag();
        canvas.LostMouseCapture += (_, _) => FinishDrag();
        Refresh(0);
        status.Text = "文字をドラッグすると位置を補正できます。空欄の個別色は全体色に従います。";
    }

    private int Selected => groups.SelectedIndex;
    private int RequireSelection() => Selected >= 0 ? Selected : throw new ArgumentException("グループを選択してください。");
    private string TextOf(TextSegment group) => draft.Text.Substring(group.Start, group.Length);

    private Button Button(string label, Action action)
    {
        var button = new Button { Content = label, Padding = new Thickness(7, 3, 7, 3), Margin = new Thickness(2) };
        button.Click += (_, _) =>
        {
            try { status.Text = ""; action(); }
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
        Replace(i, next);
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
        undo.Push(draft);
        draft = next;
        Refresh(Selected);
    }

    private void Refresh(int selection)
    {
        refreshing = true;
        groups.ItemsSource = draft.Groups.Select(TextOf).ToArray();
        groups.SelectedIndex = Math.Min(Math.Max(0, selection), draft.Groups.Length - 1);
        refreshing = false;
        LoadFields();
        Draw();
    }

    private void LoadFields()
    {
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
        canvas.Children.Clear();
        double size = parameter.FontSize.GetFirstValue();
        if (!double.IsFinite(size) || size < 1 || size > 1000) size = 48;
        System.Numerics.Vector2[] placements;
        try
        {
            placements = JustificationSource.Preview(parameter, draft, (float)size);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or SharpGen.Runtime.SharpGenException)
        {
            status.Text = $"プレビューを表示できません。{e.Message}";
            return;
        }
        var locations = placements.Select((p, i) => p + new System.Numerics.Vector2(
            (float)draft.Groups[i].X, (float)draft.Groups[i].Y)).ToArray();
        double left = Origin - Math.Min(0, locations.Select(p => p.X * Zoom).DefaultIfEmpty().Min());
        double top = Origin - Math.Min(0, locations.Select(p => p.Y * Zoom).DefaultIfEmpty().Min());
        canvas.Width = Math.Max(750, left + locations.Select(p => p.X * Zoom).DefaultIfEmpty().Max() + 450);
        canvas.Height = Math.Max(500, top + locations.Select(p => p.Y * Zoom).DefaultIfEmpty().Max() + 200);
        for (int i = 0; i < draft.Groups.Length; i++)
        {
            var g = draft.Groups[i];
            var color = g.Color is uint argb ? Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16),
                (byte)(argb >> 8), (byte)argb) : parameter.TextColor;
            var label = new TextBlock { Text = TextOf(g), FontFamily = new FontFamily(parameter.Font),
                FontSize = size * Zoom, Foreground = new SolidColorBrush(color),
                Background = i == Selected ? new SolidColorBrush(Color.FromRgb(30, 64, 104)) : Brushes.Transparent,
                RenderTransform = new MatrixTransform(new Matrix(g.ScaleX, 0, 0, g.ScaleY, 0, 0)) };
            var matrix = ((MatrixTransform)label.RenderTransform).Matrix;
            matrix.Rotate(g.Rotation);
            label.RenderTransform = new MatrixTransform(matrix);
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var bounds = label.RenderTransform.TransformBounds(new Rect(label.DesiredSize));
            canvas.Width = Math.Max(canvas.Width, left + locations[i].X * Zoom + bounds.Right + 30);
            canvas.Height = Math.Max(canvas.Height, top + locations[i].Y * Zoom + bounds.Bottom + 30);
            Canvas.SetLeft(label, left + locations[i].X * Zoom);
            Canvas.SetTop(label, top + locations[i].Y * Zoom);
            int index = i;
            label.MouseLeftButtonDown += (_, e) =>
            {
                refreshing = true;
                groups.SelectedIndex = index;
                refreshing = false;
                LoadFields();
                drag = (index, e.GetPosition(canvas), draft.Groups[index]);
                canvas.CaptureMouse();
                e.Handled = true;
            };
            canvas.Children.Add(label);
        }
        if (parameter.Mode == Prototype.Mode.FixedWidth && parameter.Width.GetFirstValue() is var width &&
            double.IsFinite(width) && width is >= 0 and <= 10000)
        {
            double x = left + width * Zoom;
            canvas.Width = Math.Max(canvas.Width, x + 90);
            canvas.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = x, X2 = x, Y1 = 28, Y2 = canvas.Height,
                Stroke = Brushes.SlateGray, StrokeDashArray = new DoubleCollection([4, 4]), IsHitTestVisible = false
            });
            var guide = new TextBlock { Text = $"{width:F1} px", Foreground = Brushes.LightGray, IsHitTestVisible = false };
            Canvas.SetLeft(guide, x + 4);
            Canvas.SetTop(guide, 8);
            canvas.Children.Add(guide);
        }
    }

    private void DragMove(object sender, MouseEventArgs e)
    {
        if (drag is not { } active || e.LeftButton != MouseButtonState.Pressed) return;
        var delta = e.GetPosition(canvas) - active.Start;
        if (canvas.Children[active.Index] is TextBlock label)
        {
            var transform = ((MatrixTransform)label.RenderTransform).Matrix;
            transform.OffsetX = delta.X;
            transform.OffsetY = delta.Y;
            label.RenderTransform = new MatrixTransform(transform);
        }
        dragDelta = delta / Zoom;
    }

    private Vector dragDelta;
    private void FinishDrag()
    {
        if (drag is not { } active) return;
        drag = null;
        canvas.ReleaseMouseCapture();
        var next = active.Original with { X = Math.Clamp(active.Original.X + dragDelta.X, -100000, 100000),
            Y = Math.Clamp(active.Original.Y + dragDelta.Y, -100000, 100000) };
        dragDelta = default;
        if (next == active.Original) Draw();
        else Replace(active.Index, next);
    }
}
