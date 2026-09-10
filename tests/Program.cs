using HiddenFinder;
using System.Security.AccessControl;
using System.Security.Principal;

var root = Path.Combine(Path.GetTempPath(), "HiddenFinder-check-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
void Check(bool condition, string message) { if (!condition) throw new Exception(message); Console.WriteLine("PASS: " + message); }
try
{
    var visible = Directory.CreateDirectory(Path.Combine(root, "visible"));
    var hidden = Directory.CreateDirectory(Path.Combine(root, "hidden-folder"));
    hidden.Attributes |= FileAttributes.Hidden;
    File.WriteAllText(Path.Combine(root, "normal.txt"), "normal");
    File.WriteAllText(Path.Combine(hidden.FullName, "inherited-only.txt"), "normal");
    var secret = Path.Combine(visible.FullName, "숨김,파일.txt");
    File.WriteAllText(secret, "secret"); File.SetAttributes(secret, FileAttributes.Hidden | FileAttributes.System);
    var nested = Path.Combine(hidden.FullName, "nested.txt");
    File.WriteAllText(nested, "nested"); File.SetAttributes(nested, FileAttributes.Hidden);
    var found = new List<FoundEntry>();
    var result = Scanner.Scan(root, p => found.AddRange(p.Entries), CancellationToken.None);
    Check(found.Count == 3, "recursive hidden file and folder discovery without inherited false positives");
    Check(found.Single(x => x.FullPath == secret).IsSystem, "system and hidden attributes preserved");
    Check(result.Inspected == 6 && result.Skipped == 0, "all entries inspected");
    using var cts = new CancellationTokenSource(); cts.Cancel();
    bool cancelled = false;
    try { Scanner.Scan(root, _ => { }, cts.Token); } catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled, "cancellation observed");
    var csv = Path.Combine(root, "results.csv");
    Scanner.WriteCsv(csv, found.Append(new FoundEntry("=SUM(1)", "a\"b", false, 0, DateTime.Now, false, false)));
    var content = File.ReadAllText(csv);
    Check(content.Contains("\"숨김,파일.txt\"") && content.Contains("\"a\"\"b\"") && content.Contains("'=SUM(1)"), "CSV unicode escaping and formula protection");
    Check(File.ReadAllBytes(csv).Take(3).SequenceEqual(new byte[] { 239, 187, 191 }), "CSV UTF-8 BOM for Excel");
    var missing = Scanner.Scan(Path.Combine(root, "missing"), _ => { }, CancellationToken.None);
    Check(missing.Skipped == 1, "unavailable directory skipped");
    var systemOnly = Path.Combine(root, "system-only.bin");
    File.WriteAllText(systemOnly, "system"); File.SetAttributes(systemOnly, FileAttributes.System);
    var host = Path.Combine(root, "normal.txt");
    File.WriteAllText(host + ":payload", "secret ADS");
    File.WriteAllText(host + ":empty", "");
    File.WriteAllText(root + ":root-note", "root ADS");
    File.WriteAllText(visible.FullName + ":folder-note", "folder ADS");
    found.Clear();
    Scanner.Scan(root, p => found.AddRange(p.Entries), CancellationToken.None);
    Check(found.Count(x => x.StreamName is not null) == 4, "file, empty, root and subdirectory ADS discovered without duplicates");
    var payload = found.Single(x => x.StreamName == ":payload:$DATA");
    Check(payload.Size == 10 && payload.ExplorerPath == host && !payload.IsHidden && payload.Kind == "ADS", "ADS size, owner path and classification correct");
    Check(found.Single(x => x.FullPath == systemOnly).AttributesLabel == "시스템", "system-only entries are not mislabeled hidden");
    found.Clear();
    Scanner.Scan(root, p => found.AddRange(p.Entries), CancellationToken.None, new ScanOptions(false, false));
    Check(found.Count == 3, "basic hidden-only mode excludes system-only entries and ADS");
    var blocked = Directory.CreateDirectory(Path.Combine(root, "blocked"));
    File.WriteAllText(Path.Combine(blocked.FullName, "unreachable.txt"), "private");
    var originalAcl = blocked.GetAccessControl();
    var restrictedAcl = blocked.GetAccessControl();
    restrictedAcl.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny));
    try
    {
        blocked.SetAccessControl(restrictedAcl);
        found.Clear();
        var blockedResult = Scanner.Scan(root, p => found.AddRange(p.Entries), CancellationToken.None);
        Check(blockedResult.Skipped > 0 && found.Any(x => x.FullPath == blocked.FullName && x.Issue is not null), "denied directory reports exact path and reason");
    }
    finally
    {
        var restoreAcl = new DirectorySecurity();
        restoreAcl.SetSecurityDescriptorBinaryForm(originalAcl.GetSecurityDescriptorBinaryForm(), AccessControlSections.Access);
        blocked.SetAccessControl(restoreAcl);
    }
    for (var i = 0; i < 300; i++)
    {
        var extra = Path.Combine(root, $"extra-{i}.txt");
        File.WriteAllText(extra, "x"); File.SetAttributes(extra, FileAttributes.Hidden);
    }
    using var activeCancellation = new CancellationTokenSource();
    var partial = new List<FoundEntry>();
    cancelled = false;
    try
    {
        Scanner.Scan(root, p => { partial.AddRange(p.Entries); if (partial.Count >= 128) activeCancellation.Cancel(); }, activeCancellation.Token);
    }
    catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled && partial.Count >= 128 && partial.Count < 308, "in-flight cancellation preserves a bounded partial result");
    Console.WriteLine("All scanner checks passed.");
}
finally
{
    foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
    Directory.Delete(root, true);
}
