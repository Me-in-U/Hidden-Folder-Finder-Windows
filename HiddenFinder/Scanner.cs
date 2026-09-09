using System.IO;
using System.Text;

namespace HiddenFinder;

public sealed record FoundEntry(string Name, string FullPath, bool IsDirectory, long? Size, DateTime Modified, bool IsSystem, bool IsLink)
{
    public string Kind => IsDirectory ? "폴더" : "파일";
    public string Icon => IsDirectory ? "\uE8B7" : "\uE7C3";
    public string SizeLabel => Size is null ? "—" : Size < 1024 ? $"{Size:N0} B" : Size < 1048576 ? $"{Size / 1024d:N1} KB" : Size < 1073741824 ? $"{Size / 1048576d:N1} MB" : $"{Size / 1073741824d:N2} GB";
    public string AttributesLabel => "숨김" + (IsSystem ? ", 시스템" : "") + (IsLink ? ", 링크" : "");
}

public sealed record ScanProgress(IReadOnlyList<FoundEntry> Entries, long Inspected, int Skipped, int LinksSkipped, string CurrentPath);
public sealed record ScanResult(long Inspected, int Skipped, int LinksSkipped);

public static class Scanner
{
    public static ScanResult Scan(string root, Action<ScanProgress> report, CancellationToken cancellation)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        var batch = new List<FoundEntry>();
        long inspected = 0;
        int skipped = 0, links = 0;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        string current = root;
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
                            if (attributes.HasFlag(FileAttributes.Hidden))
                                batch.Add(new FoundEntry(item.Name, item.FullName, directory,
                                    item is FileInfo file && !link ? file.Length : null,
                                    item.LastWriteTime, attributes.HasFlag(FileAttributes.System), link));
                            if (directory)
                            {
                                if (link) links++;
                                else pending.Push(item.FullName);
                            }
                        }
                        catch (Exception ex) when (IsPathError(ex)) { skipped++; }
                        if (batch.Count >= 128 || timer.ElapsedMilliseconds >= 120) Flush();
                    }
                }
                catch (Exception ex) when (IsPathError(ex)) { skipped++; }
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
            writer.WriteLine(string.Join(",", new[] { entry.Name, entry.FullPath, entry.Kind, entry.Size?.ToString() ?? "", entry.Modified.ToString("yyyy-MM-dd HH:mm:ss"), entry.AttributesLabel }.Select(CsvCell)));
    }

    private static string CsvCell(string value)
    {
        // Neutralize spreadsheet formulas in filenames and escape RFC 4180 cells.
        if (value.Length > 0 && "=+-@\t\r\n".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
