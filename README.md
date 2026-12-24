# Installed Software List

See which programs are installed on this PC, search and sort the list, and save it as CSV or a report.
Part of Windows Utility Hub. One small `.exe`, no installer, no administrator rights.

## Features
| Action | Notes |
|---|---|
| List | Name, version, publisher, install date, size and type (64-bit, 32-bit, per-user) of each program. |
| Search | Type part of a name, publisher or version. Several words must all match. |
| Sort | Click any column heading. Click again to reverse. Versions sort by number (1.9 before 1.10). |
| Total | Count of programs shown and their total size. Programs that do not state a size add nothing. |
| Save as CSV | UTF-8 with BOM. Cells starting with `=`, `+`, `-` or `@` get a leading apostrophe so a spreadsheet cannot run them as formulas. |
| Save report | A simple web page (.html) or text file (.txt). |
| Open Apps settings | Opens Windows Settings, Installed apps (`ms-settings:appsfeatures`). |

Exports contain what is currently shown (after search and sort), and are only written when you choose a file.
**There is no uninstall feature in version 1.0.** Use Open Apps settings to remove a program.

## How it works
- Reads the `Uninstall` registry keys with read-only access: `HKLM` 64-bit, `HKLM` WOW6432Node (32-bit), `HKCU` and `HKCU` WOW6432Node.
- Hides what the Windows Apps list hides: `SystemComponent=1`, entries with no `DisplayName`, entries with `ParentKeyName` (updates), and `ReleaseType` of Update, Hotfix or Security Update.
- Removes exact duplicates across the views (same name, version, publisher, date and size). The 64-bit entry is kept.
- The list can still differ a little from the Windows Apps page, which also lists Store apps. Store (MSIX) apps are not included.
- Size is the `EstimatedSize` a program states. It is an estimate and many programs state none.

## Security
- Read-only local registry reads. No network requests, no telemetry, nothing stored.
- The list is only written to disk when you save an export.

## Build and test
```powershell
cd source; dotnet build -c Release            # bin\Release\net48\InstalledSoftware.exe
cd ..\tests; dotnet run -c Release            # unit tests with fake registry data
dotnet run -c Release -- --live               # also reads the real registry; prints counts only
```

## Screenshots
`WUH_SAMPLE=1` shows made-up programs so screenshots never reveal a real PC's software. Without it, the app always reads the registry.

## Download and verify
- Download `InstalledSoftware.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/InstalledSoftware/releases/latest).
- Check the file before running it: `(Get-FileHash .\InstalledSoftware.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/installed-software

## Licence
[MIT](LICENSE).
