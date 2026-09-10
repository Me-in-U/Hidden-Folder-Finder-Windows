using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;

namespace HiddenFinder;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<FoundEntry> entries = new();
    private readonly ICollectionView view;
    private CancellationTokenSource? cancellation;
    private int folders;
    private int files, streams, issues;
    private bool scanning;
    private bool hasSearched;

    public MainWindow()
    {
        InitializeComponent();
        view = CollectionViewSource.GetDefaultView(entries);
        view.Filter = Matches;
        ResultsGrid.ItemsSource = view;
        Closing += (_, _) => cancellation?.Cancel();
        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && Directory.Exists(args[1])) PathBox.Text = Path.GetFullPath(args[1]);
    }

    private bool Matches(object item)
    {
        var entry = (FoundEntry)item;
        var query = FilterBox.Text.Trim();
        return (KindBox.SelectedIndex != 1 || entry.Kind == "폴더")
            && (KindBox.SelectedIndex != 2 || entry.Kind == "파일")
            && (KindBox.SelectedIndex != 3 || entry.StreamName is not null)
            && (KindBox.SelectedIndex != 4 || entry.Issue is not null)
            && (query.Length == 0 || entry.FullPath.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "숨겨진 항목을 검색할 폴더 선택", Multiselect = false };
        if (Directory.Exists(PathBox.Text)) dialog.InitialDirectory = PathBox.Text;
        if (dialog.ShowDialog(this) == true) PathBox.Text = dialog.FolderName;
    }

    private void QuickFolder_Click(object sender, RoutedEventArgs e)
    {
        if (scanning) return;
        if (Enum.TryParse<Environment.SpecialFolder>((string)((Button)sender).Tag, out var folder))
            PathBox.Text = Environment.GetFolderPath(folder);
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        if (scanning) return;
        var root = PathBox.Text.Trim().Trim('"');
        if (!Directory.Exists(root)) { MessageBox.Show(this, "존재하는 폴더를 선택하거나 전체 경로를 입력해주세요.", "폴더 확인", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        root = Path.GetFullPath(root);
        PathBox.Text = root;
        var options = new ScanOptions(SystemOption.IsChecked == true, StreamsOption.IsChecked == true);
        entries.Clear(); folders = files = streams = issues = 0; hasSearched = true;
        cancellation = new CancellationTokenSource();
        SetBusy(true);
        UpdateCounts();
        StatusLabel.Text = "검색 중...";
        var elapsed = Stopwatch.StartNew();
        try
        {
            // Synchronous dispatcher delivery bounds the pending UI work and preserves final ordering.
            var result = await Task.Run(() => Scanner.Scan(root, progress => Dispatcher.Invoke(() =>
            {
                foreach (var entry in progress.Entries) { entries.Add(entry); if (entry.Issue is not null) issues++; else if (entry.StreamName is not null) streams++; else if (entry.IsDirectory) folders++; else files++; }
                UpdateCounts();
                DetailLabel.Text = progress.CurrentPath;
                DetailLabel.ToolTip = progress.CurrentPath;
                StatusLabel.Text = $"{progress.Inspected:N0}개 확인 | 확인 필요 {progress.Skipped:N0}개 | 폴더 링크 제외 {progress.LinksSkipped:N0}개";
            }), cancellation.Token, options));
            StatusLabel.Text = $"검색 완료 | {result.Inspected:N0}개 확인 | 확인 필요 {result.Skipped:N0}개 | 폴더 링크 제외 {result.LinksSkipped:N0}개 | {elapsed.Elapsed.TotalSeconds:N1}초";
            DetailLabel.Text = result.Skipped > 0 ? "확인하지 못한 경로가 있습니다. 종류 필터에서 확인 필요를 선택하면 경로와 사유를 볼 수 있습니다." : "검색이 완료되었습니다. 항목을 두 번 클릭하면 탐색기에서 위치를 엽니다.";
        }
        catch (OperationCanceledException) { StatusLabel.Text = "검색 중지 | " + StatusLabel.Text; DetailLabel.Text = "중지하기 전까지 발견한 결과입니다. 다시 검색하면 처음부터 시작합니다."; }
        catch (Exception ex) { StatusLabel.Text = "검색 실패"; DetailLabel.Text = ex.Message; Console.Error.WriteLine(ex); MessageBox.Show(this, ex.Message, "검색 오류", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { cancellation.Dispose(); cancellation = null; SetBusy(false); UpdateCounts(); }
    }

    private void SetBusy(bool value)
    {
        scanning = value;
        ScanButton.IsEnabled = ChooseButton.IsEnabled = PathBox.IsEnabled = SystemOption.IsEnabled = StreamsOption.IsEnabled = !value;
        CancelButton.Visibility = BusyBar.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        CancelButton.IsEnabled = true;
        ExportButton.IsEnabled = !value && entries.Count > 0;
    }

    private void UpdateCounts()
    {
        TotalLabel.Text = (folders + files + streams).ToString("N0"); FolderLabel.Text = folders.ToString("N0"); FileLabel.Text = files.ToString("N0");
        AdsLabel.Text = $"ADS {streams:N0}개 / 확인 필요 {issues:N0}개";
        EmptyPanel.Visibility = view.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        EmptyTitle.Text = scanning ? "숨겨진 항목을 찾고 있습니다" : entries.Count > 0 ? "필터에 맞는 항목이 없습니다" : hasSearched ? "발견한 숨겨진 항목이 없습니다" : "어디를 살펴볼까요?";
        EmptyDescription.Text = scanning ? "폴더 크기에 따라 시간이 걸릴 수 있습니다." : entries.Count > 0 ? "검색어나 항목 종류를 바꿔보세요." : hasSearched ? "검색 상태를 확인하거나 다른 폴더를 선택해보세요." : "폴더를 선택하고 검색 시작을 눌러주세요.";
    }

    private void Filter_Changed(object sender, TextChangedEventArgs e) { if (view is null) return; view.Refresh(); UpdateCounts(); }
    private void Kind_Changed(object sender, SelectionChangedEventArgs e) { if (view is null) return; view.Refresh(); UpdateCounts(); }
    private void Cancel_Click(object sender, RoutedEventArgs e) { cancellation?.Cancel(); CancelButton.IsEnabled = false; }
    private void PathBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) Scan_Click(sender, e); }
    private void Results_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(ResultsGrid, e.OriginalSource as DependencyObject) is DataGridRow) Reveal();
    }
    private void Reveal_Click(object sender, RoutedEventArgs e) => Reveal();
    private void Reveal()
    {
        if (ResultsGrid.SelectedItem is not FoundEntry entry) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{entry.ExplorerPath}\"") { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "탐색기 열기 실패"); }
    }
    private void CopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (ResultsGrid.SelectedItem is not FoundEntry entry) return;
        try { Clipboard.SetText(entry.FullPath); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "경로 복사 실패"); }
    }
    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "CSV 파일 (*.csv)|*.csv", FileName = $"hidden-items-{DateTime.Now:yyyyMMdd-HHmmss}.csv" };
        if (dialog.ShowDialog(this) != true) return;
        try { Scanner.WriteCsv(dialog.FileName, view.Cast<FoundEntry>()); StatusLabel.Text = "현재 필터와 정렬이 적용된 결과를 CSV로 저장했습니다."; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "CSV 저장 실패", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
