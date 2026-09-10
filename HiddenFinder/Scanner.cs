using System.IO;
using System.Text;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace HiddenFinder;

public sealed record FoundEntry(string Name, string FullPath, bool IsDirectory, long? Size, DateTime Modified, bool IsSystem, bool IsLink,
    bool IsHidden = true, string? StreamName = null, string? Issue = null, string? HostPath = null)
{
    public string Kind => Issue is not null ? "확인 필요" : StreamName is not null ? "ADS" : IsDirectory ? "폴더" : "파일";
    public string ExplorerPath => HostPath ?? FullPath;
    public string ModifiedLabel => Modified == DateTime.MinValue ? "—" : Modified.ToString("yyyy-MM-dd HH:mm");
    public string Icon => IsDirectory ? "\uE8B7" : "\uE7C3";
    public string SizeLabel => Size is null ? "—" : Size < 1024 ? $"{Size:N0} B" : Size < 1048576 ? $"{Size / 1024d:N1} KB" : Size < 1073741824 ? $"{Size / 1048576d:N1} MB" : $"{Size / 1073741824d:N2} GB";
    public string AttributesLabel => Issue ?? string.Join(", ", new[] { IsHidden ? "숨김" : null, IsSystem ? "시스템" : null, IsLink ? "링크" : null, StreamName is not null ? "대체 데이터 스트림" : null }.Where(x => x is not null));
}

public sealed record ScanOptions(bool IncludeSystem = true, bool IncludeStreams = true);

public sealed record ScanProgress(IReadOnlyList<FoundEntry> Entries, long Inspected, int Skipped, int LinksSkipped, string CurrentPath);
public sealed record ScanResult(long Inspected, int Skipped, int LinksSkipped);

public static class Scanner
{
    public static ScanResult Scan(string root, Action<ScanProgress> report, CancellationToken cancellation, ScanOptions? options = null)
    {
        options ??= new ScanOptions();
        var pending = new Stack<string>();
        pending.Push(root);
        var batch = new List<FoundEntry>();
        long inspected = 0;
        int skipped = 0, links = 0;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        string current = root;
        bool unsupportedReported = false;
        void Problem(string path, string message)
        {
            skipped++;
            batch.Add(new FoundEntry(Path.GetFileName(path), path, false, null, DateTime.MinValue, false, false, false, Issue: message));
        }
        void CheckStreams(FileSystemInfo item)
        {
            if (!options.IncludeStreams || item.Attributes.HasFlag(FileAttributes.ReparsePoint)) return;
            try
            {
                foreach (var stream in NativeStreams.Enumerate(item.FullName, cancellation))
                {
                    batch.Add(new FoundEntry(item.Name + stream.Name, item.FullName + stream.Name, false,
                        stream.Size, item.LastWriteTime, item.Attributes.HasFlag(FileAttributes.System), false,
                        item.Attributes.HasFlag(FileAttributes.Hidden), stream.Name, HostPath: item.FullName));
                    if (batch.Count >= 128 || timer.ElapsedMilliseconds >= 120) Flush();
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode is 87 or 50 or 1)
                {
                    if (!unsupportedReported) { Problem(item.FullName, "이 위치에서 ADS 조회를 지원하지 않습니다."); unsupportedReported = true; }
                }
                else Problem(item.FullName, $"ADS 조회 실패 ({ex.NativeErrorCode}): {ex.Message}");
            }
        }
        void Flush()
        {
            report(new ScanProgress(batch.ToArray(), inspected, skipped, links, current));
            batch.Clear();
            timer.Restart();
        }
        try
        {
            while (pending.TryPop(out var path))
            {
                cancellation.ThrowIfCancellationRequested();
                current = path;
                try
                {
                    CheckStreams(new DirectoryInfo(path));
                    // Stream entries so a large directory does not require a second in-memory list.
                    foreach (var item in new DirectoryInfo(path).EnumerateFileSystemInfos())
                    {
                        cancellation.ThrowIfCancellationRequested();
                        try
                        {
                            var attributes = item.Attributes;
                            inspected++;
                            var directory = attributes.HasFlag(FileAttributes.Directory);
                            var link = attributes.HasFlag(FileAttributes.ReparsePoint);
                            if (attributes.HasFlag(FileAttributes.Hidden) || (options.IncludeSystem && attributes.HasFlag(FileAttributes.System)))
                                batch.Add(new FoundEntry(item.Name, item.FullName, directory,
                                    item is FileInfo file && !link ? file.Length : null,
                                    item.LastWriteTime, attributes.HasFlag(FileAttributes.System), link, attributes.HasFlag(FileAttributes.Hidden)));
                            if (directory)
                            {
                                if (link) links++;
                                else pending.Push(item.FullName);
                            }
                            else CheckStreams(item);
                        }
                        catch (Exception ex) when (IsPathError(ex)) { Problem(item.FullName, ex.Message); }
                        if (batch.Count >= 128 || timer.ElapsedMilliseconds >= 120) Flush();
                    }
                }
                catch (Exception ex) when (IsPathError(ex)) { Problem(path, ex.Message); }
                if (timer.ElapsedMilliseconds >= 120) Flush();
            }
            return new ScanResult(inspected, skipped, links);
        }
        finally { Flush(); }
    }

    private static bool IsPathError(Exception ex) => ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;

    public static void WriteCsv(string path, IEnumerable<FoundEntry> entries)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine("이름,전체 경로,종류,크기(bytes),수정한 날짜,속성");
        foreach (var entry in entries)
            writer.WriteLine(string.Join(",", new[] { entry.Name, entry.FullPath, entry.Kind, entry.Size?.ToString() ?? "", entry.ModifiedLabel, entry.AttributesLabel }.Select(CsvCell)));
    }

    private static string CsvCell(string value)
    {
        // Neutralize spreadsheet formulas in filenames and escape RFC 4180 cells.
        if (value.Length > 0 && "=+-@\t\r\n".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

internal static class NativeStreams
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StreamData
    {
        public long Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 296)] public string Name;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr FindFirstStreamW(string path, int level, out StreamData data, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindNextStreamW(IntPtr handle, out StreamData data);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindClose(IntPtr handle);

    public static IEnumerable<(string Name, long Size)> Enumerate(string path, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var full = Path.GetFullPath(path);
        var extended = full.StartsWith(@"\\?\") ? full : full.StartsWith(@"\\") ? @"\\?\UNC\" + full[2..] : @"\\?\" + full;
        var handle = FindFirstStreamW(extended, 0, out var data, 0);
        if (handle == new IntPtr(-1))
        {
            var error = Marshal.GetLastWin32Error();
            if (error == 38) yield break;
            throw new Win32Exception(error);
        }
        try
        {
            do
            {
                cancellation.ThrowIfCancellationRequested();
                if (data.Name != "::$DATA") yield return (data.Name, data.Size);
            } while (FindNextStreamW(handle, out data));
            var error = Marshal.GetLastWin32Error();
            if (error != 38) throw new Win32Exception(error);
        }
        finally { FindClose(handle); }
    }
}
