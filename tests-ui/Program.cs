using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using HiddenFinder;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var root = Path.Combine(Path.GetTempPath(), "HiddenFinder-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var app = new App(); app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var window = new MainWindow();
        T Get<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
        void Check(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("PASS: " + label); }
        void Pump()
        {
            var frame = new DispatcherFrame();
            window.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, "숨겨진 자료")); folder.Attributes |= FileAttributes.Hidden;
            var file = Path.Combine(folder.FullName, "설정 백업.txt"); File.WriteAllText(file, "test"); File.SetAttributes(file, FileAttributes.Hidden);
            window.Show(); Pump();
            Check(Get<StackPanel>("EmptyPanel").IsVisible, "initial empty state renders");
            Get<TextBox>("PathBox").Text = root;
            Get<Button>("ScanButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var timeout = DateTime.UtcNow.AddSeconds(20);
            while (!Get<Button>("ScanButton").IsEnabled && DateTime.UtcNow < timeout) { Pump(); Thread.Sleep(10); }
            Check(Get<Button>("ScanButton").IsEnabled, "background scan completed");
            Check(Get<DataGrid>("ResultsGrid").Items.Count == 2, "real hidden entries appear in grid");
            Check(Get<TextBlock>("FolderLabel").Text == "1" && Get<TextBlock>("FileLabel").Text == "1", "summary counts correct");
            Get<ComboBox>("KindBox").SelectedIndex = 2; Pump();
            Check(Get<DataGrid>("ResultsGrid").Items.Count == 1, "file filter works");
            Get<TextBox>("FilterBox").Text = "no-match"; Pump();
            Check(Get<StackPanel>("EmptyPanel").IsVisible && Get<DataGrid>("ResultsGrid").Items.Count == 0, "unmatched filter state works");
            Get<TextBox>("FilterBox").Text = ""; Get<ComboBox>("KindBox").SelectedIndex = 0; Pump();
            window.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(window);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            var screenshot = Path.Combine(Path.GetTempPath(), "HiddenFinder-ui-preview.png");
            using (var stream = File.Create(screenshot)) encoder.Save(stream);
            Console.WriteLine("PREVIEW: " + screenshot);
            window.Width = 960; window.Height = window.MinHeight; Pump(); window.UpdateLayout();
            Check(Get<DataGrid>("ResultsGrid").ActualHeight > 100, "minimum window size retains usable result area");
            Check(Get<Button>("ExportButton").IsEnabled, "export available after scan");
            File.WriteAllText(file + ":payload", "sample ADS");
            Get<Button>("ScanButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            timeout = DateTime.UtcNow.AddSeconds(20);
            while (!Get<Button>("ScanButton").IsEnabled && DateTime.UtcNow < timeout) { Pump(); Thread.Sleep(10); }
            Check(Get<Button>("ScanButton").IsEnabled && Get<TextBlock>("TotalLabel").Text == "3" && Get<TextBlock>("FileLabel").Text == "1", "ADS counted separately from files");
            Get<ComboBox>("KindBox").SelectedIndex = 3; Pump();
            Check(Get<DataGrid>("ResultsGrid").Items.Count == 1 && ((FoundEntry)Get<DataGrid>("ResultsGrid").Items[0]).ExplorerPath == file, "ADS filter and explorer host path correct");
            Get<ComboBox>("KindBox").SelectedIndex = 2; Pump();
            Check(Get<DataGrid>("ResultsGrid").Items.Count == 1, "file-only filter excludes ADS");
        }
        finally
        {
            window.Close();
            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(root, true);
        }
    }
}
