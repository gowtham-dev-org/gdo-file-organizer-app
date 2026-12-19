<div align="center">

# GDO File Organizer App

**Turn a folder of mixed files into a dated collection.**

![Version](https://img.shields.io/badge/version-2026.1-5941D5)
![Windows](https://img.shields.io/badge/Windows-x64-0078D4)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![Desktop](https://img.shields.io/badge/Desktop-WPF-354057)

[Get started](#get-started) · [Workspace](#workspace) · [Build and share](#build-and-share) · [Release notes](#release-notes)

![GDO File Organizer App showing folder inputs, file type choices, actions, activity and progress](docs/workspace.png)

</div>

## Get started

1. Extract the entire Windows x64 release ZIP to a local folder. Keep the bundled runtime and other files beside **gdo-file-organizer-app.exe**.
2. Open **gdo-file-organizer-app.exe**. The portable build includes the .NET desktop runtime.
3. Browse to two separate folders. Choose a source containing the files and a destination for the organized copies.
4. Select **Photos**, **Videos**, or **All files**, then choose **Copy files**. Review the activity log before making changes to the originals.

For example, `IMG_20240101.jpg` is copied to `2024-01-01\IMG_20240101.jpg` inside the destination. The app looks for a date in `yyyyMMdd` format. Files without a recognized date can land in `0001-01-01`. Only files directly inside the source folder are scanned.

> [!WARNING]
> **Filename matches do not establish that two files are identical.** Copy skips matching names, Verify checks names only, and Delete can permanently remove originals with matching names even when the contents differ. Back up your originals and compare contents independently before confirming deletion.

## Workspace

| Area | What you can do |
| --- | --- |
| **File setup** | Type a path with autocomplete or use Browse. Hover over a long path to see it in full. |
| **File type** | Choose Photos (JPG, JPEG, PNG), Videos (MP4, MKV, AVI), or All files. |
| **Copy files** | Create date folders and copy files while keeping the originals. |
| **Verify** | Find missing filenames and optionally copy those files. |
| **Delete** | Scan for matching names and review the count before confirming permanent deletion. |
| **Activity** | Follow the current operation, review results, and save a log. Logs can include local paths. |
| **Status and progress** | Check the status at the top right and percentage below the log. The app version stays in the bottom-right corner. |
| **Reset** | Clear folder selections, file type, progress, and activity. Completed file operations remain in effect. |

## Build and share

On Windows, install the .NET 10 SDK or a compatible newer SDK. From the repository root, run this command in PowerShell.

```powershell
.\build.ps1
```

The [build script](build.ps1) runs the Release test suite, publishes a self-contained Windows x64 application, checks the executable version, and creates a ZIP. The first build may need internet access to restore packages.

**Share the ZIP** at `.artifacts/releases/gdo-file-organizer-app-v2026.1-win-x64.zip`. Each build also leaves an unpacked copy in a separate staging folder. Rebuilding the same version replaces its ZIP. Generated files are excluded from Git.

### Project structure

| Path | Purpose |
| --- | --- |
| [gdo-file-organizer-app.sln](gdo-file-organizer-app.sln) | Open this solution in Visual Studio to build and debug both projects. |
| [gdo-file-organizer-app/](gdo-file-organizer-app/) | WPF application, file services, and resources. The C# root namespace is `gdo_file_organizer_app`. |
| [gdo-file-organizer-app.Tests/](gdo-file-organizer-app.Tests/) | xUnit tests for the model and file services. |
| [build.ps1](build.ps1) | Test and package the Windows x64 release. |

### Development

```powershell
# Run the WPF app
dotnet run --project gdo-file-organizer-app

# Run the Debug test suite
dotnet test gdo-file-organizer-app.sln -c Debug --artifacts-path .artifacts

# Run the Release test suite
dotnet test gdo-file-organizer-app.sln -c Release --artifacts-path .artifacts
```

Use `YYYY.release` for the `Version` in the [app project](gdo-file-organizer-app/gdo-file-organizer-app.csproj) before publishing a new release. Start at 1 each calendar year and increment for each published release, for example `2026.1`, `2026.2`, then `2027.1`. Rebuilding keeps the same version. The footer and ZIP name use this value. Windows file metadata adds two zero components. Update the README badge, example archive name, and screenshot when releasing.

## Release notes

### 2026.1

- Adopted year-based release numbers for the app and portable ZIP.

- Standardized the solution, project files, executable, and release archive on `gdo-file-organizer-app`. The Windows title and header display **GDO File Organizer App**.

- Upgraded the WPF app and test project to .NET 10 and included tests in the solution.
- Replaced the fixed layout with a resizable two-column workspace, icon buttons, file-type tiles, and keyboard focus indicators.
- Added a [reusable WPF theme](gdo-file-organizer-app/Resources/Theme.xaml), activity empty state, progress feedback, and clearer operation errors.
- Clarified filename matching and made **No** the default choice in the final delete confirmation.
- Added the version footer and a self-contained Windows release build.
