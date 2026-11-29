using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;
using YMMTextJustification;

static class AdvancedEditorTests
{
    public static void Run()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { GestureMath(); TestWindow(); TestSdkBinding(); RenderCases(); }
            catch (Exception ex) { failure = ex; }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(60))) throw new TimeoutException("Advanced editor tests timed out.");
        if (failure is not null) throw new Exception("R16 editor regression", failure);
        Console.WriteLine("PASS R16 gesture math, handles, numeric sync, width, undo and preview JSON pixels");
    }

    private static void GestureMath()
    {
        var original = new TextSegment(0, 1, ScaleX: 2, ScaleY: 3);
        var rotated = EditorGesture.Apply(original, GestureKind.Rotate, new(10, 0), new(0, 10), new(0, 0), 1, 0, false);
        Check(Math.Abs(rotated.Rotation - 90) < 1e-10);
        var scaled = EditorGesture.Apply(original, GestureKind.Scale, new(10, 20), new(20, 60), new(0, 0), 1, 0, false);
        Check(scaled.ScaleX == 4 && scaled.ScaleY == 9);
        var locked = EditorGesture.Apply(original, GestureKind.Scale, new(10, 20), new(20, 60), new(0, 0), 1, 0, true);
        Check(locked.ScaleX == 6 && locked.ScaleY == 9);
        Check(EditorGesture.Apply(original, GestureKind.ScaleX, new(10, 20), new(-2000, 9000), new(0, 0), 1, 0, false).ScaleX == .01);
        Check(EditorGesture.Apply(original, GestureKind.Move, new(10, 20), new(15, 15), new(0, 0), .5, 0, false).X == 10);
    }

    private static void TestWindow()
    {
        var parameter = new TextJustificationShapeParameter { Text = "AV office\nあe\u0301👩‍💻", Mode = YMMTextJustification.Layout.Mode.FixedWidth };
        var window = new SegmentEditorWindow(parameter) { Opacity = 0, ShowActivated = false, ShowInTaskbar = false };
        Exception? error = null;
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                VisualTreeHelper.SetRootDpi(window, new DpiScale(1.5, 1.5));
                window.Width = 700;
                window.Height = 480;
                window.UpdateLayout();
                foreach (var name in new[] { "Rotate", "Scale", "ScaleX", "ScaleY", "Width" })
                    Check(Descendants(window).OfType<FrameworkElement>().Any(x => x.Uid == name));
                window.BeginGesture(0, GestureKind.Rotate, new(120, 100), new(100, 100));
                window.UpdateDrag(new(100, 120), false);
                window.FinishDrag();
                Check(Descendants(window).OfType<TextBox>().Any(t => t.Text == "90"));
                Click(window, "元に戻す");
                window.BeginGesture(0, GestureKind.Scale, new(110, 110), new(100, 100));
                window.UpdateDrag(new(120, 130), false);
                window.FinishDrag();
                window.BeginGesture(-1, GestureKind.Width, new(100, 0), new(0, 0));
                window.UpdateDrag(new(150, 0), false);
                window.FinishDrag();
                Check(window.ResultWidth > 400);
                Click(window, "元に戻す");
                Check(window.ResultWidth == 400);
                window.BeginGesture(0, GestureKind.Move, new(100, 100), new(0, 0));
                window.UpdateDrag(new(120, 110), false);
                window.FinishDrag();
                var boxes = Descendants(window).OfType<TextBox>().Where(b => b.Uid.Length > 0).ToDictionary(b => b.Uid);
                boxes["ScaleX"].Text = "NaN";
                Click(window, "数値と色を反映");
                Check(window.IsVisible);
                boxes["ScaleX"].Text = "2";
                boxes["OffsetX"].Text = "25";
                boxes["TargetWidth"].Text = "450";
                Click(window, "数値と色を反映");
                Check(window.ResultWidth == 450 && boxes["OffsetX"].Text == "25");
                var canvas = Descendants(window).OfType<Canvas>().Single();
                window.BeginGesture(0, GestureKind.Move, new(100, 100), new(0, 0));
                window.UpdateDrag(new(300, 300), false);
                canvas.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, Key.Escape)
                    { RoutedEvent = Keyboard.KeyDownEvent });
                Check(boxes["OffsetX"].Text == "25");
                canvas.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, Key.Right)
                    { RoutedEvent = Keyboard.KeyDownEvent });
                Check(boxes["OffsetX"].Text == "26");
                Click(window, "確定");
                Check(window.Result is not null);
                var result = SegmentLayout.Read(window.Result, parameter.Text).Groups[0];
                Check(result.ScaleX == 2 && result.ScaleY == 3 && result.X == 26 && result.Y > 0);
                Check(parameter.SegmentData == "" && parameter.Width.GetFirstValue() == 400);
            }
            catch (Exception ex) { error = ex; window.Close(); }
        }));
        window.ShowDialog();
        if (error is not null) throw error;
        var empty = new SegmentEditorWindow(new TextJustificationShapeParameter { Text = "" });
        empty.Close();
    }

    private static void TestSdkBinding()
    {
        var parameter = new TextJustificationShapeParameter { Text = "日本語", Mode = YMMTextJustification.Layout.Mode.FixedWidth };
        var editorAttribute = new SegmentEditorAttribute();
        var editor = (SegmentEditorButton)editorAttribute.Create();
        var cache = new YukkuriMovieMaker.Commons.PropertiesCache();
        var property = new YukkuriMovieMaker.Commons.ItemProperty(parameter, parameter,
            typeof(TextJustificationShapeParameter).GetProperty(nameof(TextJustificationShapeParameter.SegmentData))!, cache);
        editorAttribute.SetBindings(editor, [property]);
        int begin = 0, end = 0;
        editor.BeginEdit += (_, _) => begin++;
        editor.EndEdit += (_, _) => end++;
        Exception? failure = null;
        editor.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            var dialog = System.Windows.Interop.HwndSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>()
                .Select(s => s.RootVisual).OfType<SegmentEditorWindow>().Single();
            Click(dialog, "1文字ずつに分割");
            Descendants(dialog).OfType<TextBox>().Single(t => t.Uid == "TargetWidth").Text = "900";
            Click(dialog, "キャンセル");
        }));
        editor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(begin == 0 && end == 0 && parameter.SegmentData == "" && parameter.Width.GetFirstValue() == 400);
        editor.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            var dialog = System.Windows.Interop.HwndSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>()
                .Select(s => s.RootVisual).OfType<SegmentEditorWindow>().Single();
            try
            {
                Click(dialog, "1文字ずつに分割");
                Descendants(dialog).OfType<TextBox>().Single(t => t.Uid == "TargetWidth").Text = "520";
                Click(dialog, "確定");
            }
            catch (Exception ex) { failure = ex; dialog.Close(); }
        }));
        editor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (failure is not null) throw failure;
        Check(begin == 1 && end == 1 && parameter.Width.GetFirstValue() == 520);
        Check(SegmentLayout.Read(parameter.SegmentData, parameter.Text).Groups.Length == 3);
        editorAttribute.ClearBindings(editor);
        Check(!editor.IsEnabled);
        Console.WriteLine("PASS R16 SDK Create2 binding commits one edit transaction with width and segment data");
    }

    private static void RenderCases()
    {
        var folder = Path.GetFullPath(".ci/editor-preview");
        Directory.CreateDirectory(folder);
        foreach (var (name, text) in new[] { ("japanese", "日本語の長い文章\n短い行"),
            ("mixed", "AV office e\u0301 👩‍💻\n全角ＡとASCII"), ("empty", ""), ("long", new string('あ', 1200)) })
        {
            var parameter = new TextJustificationShapeParameter { Text = text, Mode = YMMTextJustification.Layout.Mode.FixedWidth, JustifyLast = true };
            var layout = SegmentLayout.Read("", text);
            if (layout.Groups.Length > 0)
            {
                layout = layout.SplitCharacters(0);
                layout.Groups[0] = layout.Groups[0] with { X = -30, Y = -15, Rotation = -25, ScaleX = 1.7, ScaleY = .6, Color = 0xffff0000 };
            }
            parameter.SegmentData = layout.Save();
            var frame = LayoutPreview.Render(parameter, layout, 380);
            var repeated = LayoutPreview.Render(parameter, SegmentLayout.Read(layout.Save(), text), 380);
            int stride = frame.Image.PixelWidth * 4;
            var pixels = new byte[stride * frame.Image.PixelHeight];
            var other = new byte[pixels.Length];
            frame.Image.CopyPixels(pixels, stride, 0);
            repeated.Image.CopyPixels(other, stride, 0);
            Check(frame.Zoom == repeated.Zoom && frame.Left == repeated.Left && frame.Top == repeated.Top && pixels.SequenceEqual(other));
            Check(frame.Image.PixelWidth <= 2048 && frame.Image.PixelHeight <= 1200);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(frame.Image));
            using var file = File.Create(Path.Combine(folder, name + ".png"));
            encoder.Save(file);
            Console.WriteLine($"PASS R16 preview {name}: {frame.Image.PixelWidth}x{frame.Image.PixelHeight} zoom={frame.Zoom:F6} identical pixels after segment JSON");
        }
    }

    private static void Click(DependencyObject root, string label) =>
        Descendants(root).OfType<Button>().Single(b => Equals(b.Content, label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static IEnumerable<DependencyObject> Descendants(DependencyObject node)
    {
        yield return node;
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            foreach (var descendant in Descendants(child)) yield return descendant;
    }

    private static void Check(bool value)
    {
        if (!value) throw new Exception("R16 editor assertion failed.");
    }
}
