# MSIExtractor

A lightweight WinForms tool to extract MSI files with drag-and-drop.

## Features
- Drag and drop a single MSI file onto the main window
- Prompt for output base name and destination folder (defaults to MSI directory)
- Auto-appends date in `yyyyMMdd` format
- Auto-resolves folder name conflicts using Windows-style numbering
- Runs `msiexec /a` asynchronously with live stdout/stderr logging

## Requirements
- Windows
- .NET SDK 8.0+ (for building)

## Run (Development)
```powershell
dotnet run --project .\MSIExtractor\
```

## Build
```powershell
dotnet build
```

## Publish Single Executable
```powershell
dotnet publish -c Release .\MSIExtractor\MSIExtractor.csproj
```

Published output:
- `MSIExtractor/bin/Release/net8.0-windows/win-x64/publish/MSIExtractor.exe`

## Notes
This app shells out to Windows Installer:
```text
msiexec /a "<filePath>" /qb TARGETDIR="<finalFolder>"
```
