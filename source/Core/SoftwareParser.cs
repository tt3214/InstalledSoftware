using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace InstalledSoftware.Core
{
    /// <summary>Turns raw Uninstall keys into the list Windows' Apps page would show.</summary>
    public static class SoftwareParser
    {
        public static List<SoftwareEntry> Load(IRegistryReader reader)
        {
            var result = new List<SoftwareEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Machine-wide 64-bit first, so a duplicate keeps the most informative type label.
            foreach (var raw in reader.ReadAll().OrderBy(r => (int)r.Source))
            {
                var entry = Convert(raw);
                if (entry == null) continue;
                var key = string.Join("\u0001", entry.Name, entry.Version, entry.Publisher,
                    entry.InstallDate.HasValue ? entry.InstallDate.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture) : "",
                    entry.SizeKb.HasValue ? entry.SizeKb.Value.ToString(CultureInfo.InvariantCulture) : "");
                if (seen.Add(key)) result.Add(entry);
            }
            return result;
        }

        /// <summary>Null when Windows' Apps list would hide the entry.</summary>
        public static SoftwareEntry Convert(RawEntry raw)
        {
            var name = Text(raw, "DisplayName");
            if (name.Length == 0) return null;
            if (AsInt(Get(raw, "SystemComponent")) == 1) return null;
            if (Text(raw, "ParentKeyName").Length != 0) return null;
            var release = Text(raw, "ReleaseType");
            if (release.Equals("Update", StringComparison.OrdinalIgnoreCase) ||
                release.Equals("Hotfix", StringComparison.OrdinalIgnoreCase) ||
                release.Equals("Security Update", StringComparison.OrdinalIgnoreCase)) return null;

            long? size = null;
            var sizeValue = AsLong(Get(raw, "EstimatedSize"));
            if (sizeValue.HasValue && sizeValue.Value > 0) size = sizeValue.Value;

            return new SoftwareEntry
            {
                Name = name,
                Version = Text(raw, "DisplayVersion"),
                Publisher = Text(raw, "Publisher"),
                InstallDate = ParseDate(Text(raw, "InstallDate")),
                SizeKb = size,
                Source = raw.Source,
            };
        }

        /// <summary>Accepts only a real calendar date written as yyyyMMdd.</summary>
        public static DateTime? ParseDate(string text)
        {
            if (text == null || text.Length != 8) return null;
            if (DateTime.TryParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d.Year >= 1980)
                return d;
            return null;
        }

        private static object Get(RawEntry raw, string name) => raw.Values.TryGetValue(name, out var v) ? v : null;

        private static string Text(RawEntry raw, string name)
        {
            var v = Get(raw, name);
            if (v == null) return "";
            var s = System.Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
            // Control characters (tabs, line breaks) would break a one-line list and the exports.
            var chars = s.Select(c => char.IsControl(c) ? ' ' : c).ToArray();
            return new string(chars).Trim();
        }

        private static long? AsLong(object v)
        {
            if (v is int i) return i < 0 ? (long)(uint)i : i; // REG_DWORD arrives as a signed int
            if (v is long l) return l;
            if (v is string s && long.TryParse(s.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var r)) return r;
            return null;
        }

        private static long? AsInt(object v) => AsLong(v);
    }
}