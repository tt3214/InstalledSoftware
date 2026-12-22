# Installed Software List: testing record

Only results that were actually observed are recorded here.

## Environment
| | |
|---|---|
| OS | Windows 11 Home 26H2 (build 26300) |
| Date | 2026-12-21 |
| Rights | Standard (not elevated) process |

## Automated tests
`cd tests; dotnet run -c Release -- --live`: 36 passed, 0 failed (33 unit, 3 live).
- Unit tests, using fake registry data through the `IRegistryReader` interface: field parsing, `yyyyMMdd` dates (leap day, impossible dates, wrong lengths, pre-1980),
  size values (DWORD as signed int, values above 2 GB, text, zero, negative, junk), the hiding rules (no or blank name, SystemComponent as number or text,
  ParentKeyName, ReleaseType Update/Hotfix/Security Update in any case), control characters, duplicate removal across views (and that different versions, sizes,
  publishers or dates are kept), empty registry, search (name, publisher, version, several words, special characters), sorting (all columns, both directions,
  numeric versions, empty values, tie-break, input not modified), totals (no 32-bit overflow), size and count text, CSV (formula guard on every text column,
  quoting, line breaks, header), HTML escaping, text report, empty exports, sample data.
- Live tests, reading the real registry and printing counts only: Uninstall keys are found; the parsed list has names, no duplicates and no future dates;
  every sort column works on the real list; the real list exports to CSV, HTML and text without error.

## Manual checks
- [x] The release exe started on this PC, showed the real list (46 programs) and fit in the window (2026-12-21). The capture was deleted; nothing from the real list is stored.
- [x] Sample data renders in light and dark mode without clipped text (2026-12-21).
- [x] Release exe: 76288 bytes, Microsoft Defender found no threats.

## Not tested
- [ ] The Save as CSV and Save report dialogs in the real window (the text they write is unit tested; the dialog and file write were not clicked).
- [ ] Opening the exported CSV in Excel or another spreadsheet (the formula guard is tested on the text only).
- [ ] The Open Apps settings button (not clicked).
- [ ] Clicking column headings and typing in the search box in the real window (the logic is unit tested).
- [ ] Programs that only appear in the Windows Apps list (Store/MSIX apps) are not read at all.
- [ ] How the list compares with the Windows Apps page entry by entry.
- [ ] A PC with thousands of entries (speed). 32-bit Windows. Windows 10.
- [ ] High DPI (150 % and above). Screen readers.