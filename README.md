[English](README.md) | [한국어](docs/readme/README.ko.md)

<div align="center">
  <img src="HiddenFinder/Assets/app-icon.png" width="88" alt="Hidden Finder" />
  <h1>Hidden Finder</h1>
  <p>Find hidden files, system folders and alternate data streams.</p>
  <p>Supported system | Windows x64 | C# / WPF | .NET 8</p>
  <p><a href="https://github.com/Me-in-U/HiddenFinder/releases/latest/download/HiddenFinder.exe"><strong>Download for Windows</strong></a> | <a href="https://github.com/Me-in-U/HiddenFinder/releases">Release history</a></p>
</div>

![Search results](docs/search-results.jpg)

## Run on Windows

Download the standalone executable above and open it. No separate .NET installation is required. Select a folder and start a scan. The default scan looks for the hidden attribute. Enable system items or alternate data streams (ADS) for a deeper scan.

## Review the results

- Filter by name, full path or item type. Double-click a result to open its location in Explorer.
- Check paths marked for review. Permission errors or failed stream queries can leave gaps in the results.
- Stop a long scan to inspect partial results. Export the filtered, sorted list as a UTF-8 CSV for Excel.

## Build from source

Use the .NET 8 SDK on Windows. Run these commands from the repository root.

```powershell
dotnet run --project tests/ScannerChecks.csproj -c Release
dotnet publish HiddenFinder/HiddenFinder.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```
