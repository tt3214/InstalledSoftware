using System;
using System.Collections.Generic;

namespace InstalledSoftware.Core
{
    /// <summary>Made-up programs for screenshots (WUH_SAMPLE=1), so a real PC's software list is never shown.</summary>
    public static class SampleData
    {
        public static List<SoftwareEntry> Rows()
        {
            SoftwareEntry E(string name, string ver, string pub, int y, int m, int d, long? kb, EntrySource src) =>
                new SoftwareEntry { Name = name, Version = ver, Publisher = pub, InstallDate = y == 0 ? (DateTime?)null : new DateTime(y, m, d), SizeKb = kb, Source = src };
            return new List<SoftwareEntry>
            {
                E("Example Photo Editor 3.2", "3.2.1", "Sample Imaging Ltd", 2026, 3, 14, 482000, EntrySource.Machine64),
                E("Example Archive Tool", "7.04", "Sample Tools Inc", 2025, 11, 2, 5400, EntrySource.Machine64),
                E("Example Browser", "128.0.4", "Sample Web Co", 2026, 11, 28, 612500, EntrySource.Machine64),
                E("Example Code Editor", "1.95.2", "Sample Dev Group", 2026, 9, 9, 351200, EntrySource.User),
                E("Example Media Player", "4.1.0", "Sample Media GmbH", 2024, 6, 21, 98000, EntrySource.Machine32),
                E("Example PDF Reader", "24.003", "Sample Docs Ltd", 2026, 1, 30, 305000, EntrySource.Machine64),
                E("Example Chat", "2.88.1", "Sample Talk Inc", 2026, 12, 4, 214800, EntrySource.User),
                E("Example Database Server 16", "16.2", "Sample Data Corp", 2025, 5, 17, 1450000, EntrySource.Machine64),
                E("Example Runtime 8.0 (x86)", "8.0.11", "Sample Dev Group", 2026, 10, 15, 71000, EntrySource.Machine32),
                E("Example Runtime 8.0 (x64)", "8.0.11", "Sample Dev Group", 2026, 10, 15, 76500, EntrySource.Machine64),
                E("Example Screen Recorder", "1.9", "Sample Capture", 0, 0, 0, null, EntrySource.Machine64),
                E("Example Backup Agent", "10.1.5", "Sample Backup SA", 2023, 8, 8, 128000, EntrySource.Machine64),
                E("Example Vector Drawing", "2.1.4", "Sample Imaging Ltd", 2026, 2, 6, 188600, EntrySource.Machine64),
                E("Example Music Studio", "11.0", "Sample Audio Ltd", 2025, 4, 19, 920000, EntrySource.Machine64),
            };
        }
    }
}