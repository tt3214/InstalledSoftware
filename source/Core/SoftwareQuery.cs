using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace InstalledSoftware.Core
{
    public enum SortColumn { Name, Version, Publisher, InstallDate, Size, Type }

    public static class SoftwareQuery
    {
        /// <summary>Case-insensitive match of every word against name, publisher and version.</summary>
        public static List<SoftwareEntry> Filter(IEnumerable<SoftwareEntry> all, string search)
        {
            var words = (search ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return all.Where(e => words.All(w =>
                e.Name.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                e.Publisher.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                e.Version.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
        }

        /// <summary>Stable sort. Ties (and empty values) fall back to the name.</summary>
        public static List<SoftwareEntry> Sort(IEnumerable<SoftwareEntry> rows, SortColumn column, bool ascending)
        {
            Comparison<SoftwareEntry> primary;
            switch (column)
            {
                case SortColumn.Version: primary = (a, b) => CompareVersions(a.Version, b.Version); break;
                case SortColumn.Publisher: primary = (a, b) => string.Compare(a.Publisher, b.Publisher, StringComparison.CurrentCultureIgnoreCase); break;
                case SortColumn.InstallDate: primary = (a, b) => Nullable.Compare(a.InstallDate, b.InstallDate); break;
                case SortColumn.Size: primary = (a, b) => Nullable.Compare(a.SizeKb, b.SizeKb); break;
                case SortColumn.Type: primary = (a, b) => a.Source.CompareTo(b.Source); break;
                default: primary = (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); break;
            }
            var list = rows.Select((e, i) => new { e, i }).ToList();
            list.Sort((x, y) =>
            {
                var c = primary(x.e, y.e);
                if (!ascending) c = -c;
                if (c == 0) c = string.Compare(x.e.Name, y.e.Name, StringComparison.CurrentCultureIgnoreCase);
                return c != 0 ? c : x.i.CompareTo(y.i);
            });
            return list.Select(x => x.e).ToList();
        }

        /// <summary>Compares dotted versions number by number (1.9 before 1.10); non-numeric parts compare as text.</summary>
        public static int CompareVersions(string a, string b)
        {
            var pa = (a ?? "").Split('.', '-', '_', ' ');
            var pb = (b ?? "").Split('.', '-', '_', ' ');
            for (var i = 0; i < Math.Max(pa.Length, pb.Length); i++)
            {
                var x = i < pa.Length ? pa[i] : "";
                var y = i < pb.Length ? pb[i] : "";
                var nx = long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var vx);
                var ny = long.TryParse(y, NumberStyles.None, CultureInfo.InvariantCulture, out var vy);
                int c;
                if (nx && ny) c = vx.CompareTo(vy);
                else if (x.Length == 0 && ny) c = vy == 0 ? 0 : -1; // 1.0 equals 1.0.0
                else if (y.Length == 0 && nx) c = vx == 0 ? 0 : 1;
                else c = string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
                if (c != 0) return c;
            }
            return 0;
        }

        /// <summary>Sum of the sizes that programs stated. Programs without a size add nothing.</summary>
        public static long TotalSizeKb(IEnumerable<SoftwareEntry> rows) => rows.Sum(r => r.SizeKb ?? 0);

        public static string FormatSize(long? kb)
        {
            if (!kb.HasValue) return "";
            var v = kb.Value;
            var inv = CultureInfo.InvariantCulture;
            if (v < 1024) return v.ToString(inv) + " KB";
            if (v < 1024 * 1024) return (v / 1024.0).ToString("0.#", inv) + " MB";
            return (v / 1024.0 / 1024.0).ToString("0.##", inv) + " GB";
        }

        public static string FormatDate(DateTime? d) => d.HasValue ? d.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";

        public static string CountText(int shown, int total, long totalKb)
        {
            var s = shown + (shown == 1 ? " program" : " programs");
            if (shown != total) s += " shown of " + total;
            return s + ". Total size: " + FormatSize(totalKb) + " (only programs that state a size are counted).";
        }
    }
}