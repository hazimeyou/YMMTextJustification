using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using YMMTextJustification;

static class SegmentEditorTests
{
    public static void Run()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var parameter = new TextJustificationShapeParameter { Text = "日本語" };
                var cancel = Exercise(parameter, "キャンセル");
                if (cancel is not null || parameter.SegmentData != "")
                    throw new Exception("Canceled editor changed the original layout.");
                var accepted = Exercise(parameter, "確定");
                if (accepted is null || SegmentLayout.Read(accepted, parameter.Text).Groups.Length != 3 ||
                    parameter.SegmentData != "")
                    throw new Exception("Editor did not produce an isolated three-group draft.");
                var undone = Exercise(parameter, "確定", undo: true);
                if (undone is not null) throw new Exception("Undo left a change.");
            }
            catch (Exception ex) { failure = ex; }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(15))) throw new TimeoutException("Editor test did not close.");
        if (failure is not null) throw new InvalidOperationException("Editor regression failed.", failure);
        Console.WriteLine("PASS R15 WPF editor split, undo, cancel and confirm draft");
    }

    private static string? Exercise(TextJustificationShapeParameter parameter, string finish, bool undo = false)
    {
        var window = new SegmentEditorWindow(parameter)
        {
            Opacity = 0,
            ShowActivated = false,
            ShowInTaskbar = false,
        };
        Exception? error = null;
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                Click(window, "1文字ずつに分割");
                if (undo) Click(window, "元に戻す");
                Click(window, finish);
            }
            catch (Exception ex) { error = ex; window.Close(); }
        }));
        window.ShowDialog();
        if (error is not null) throw error;
        return window.Result;
    }

    private static void Click(DependencyObject root, string label)
    {
        var button = Descendants(root).OfType<Button>().Single(b => Equals(b.Content, label));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject node)
    {
        yield return node;
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            foreach (var descendant in Descendants(child))
                yield return descendant;
    }
}
