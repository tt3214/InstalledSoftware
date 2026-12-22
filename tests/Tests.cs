using System;
using System.Collections.Generic;
using System.Linq;
using InstalledSoftware.Core;
using InstalledSoftware.Sys;

namespace InstalledSoftware.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();

        private sealed class Fake : IRegistryReader
        {
            public List<RawEntry> Items = new List<RawEntry>();
            public IEnumerable<RawEntry> ReadAll() => Items;
        }

        private static RawEntry R(EntrySource src, string name, params object[] kv)
        {
            var r = new RawEntry { KeyName = "k", Source = src };
            if (name != null) r.Values["DisplayName"] = name;
            for (var i = 0; i < kv.Length; i += 2) r.Values[(string)kv[i]] = kv[i + 1];
            return r;
        }

        private static SoftwareEntry One(RawEntry r) => SoftwareParser.Convert(r);

        private static SoftwareEntry E(string name, string ver = "", string pub = "", long? kb = null, DateTime? d = null, EntrySource s = EntrySource.Machine64) =>
            new SoftwareEntry { Name = name, Version = ver, Publisher = pub, SizeKb = kb, InstallDate = d, Source = s };

        private static int Main(string[] args)
        {
            Run("Fields are read: name, version, publisher, date, size", () =>
            {
                var e = One(R(EntrySource.Machine64, " Example App ", "DisplayVersion", "1.2.3", "Publisher", "Sample Ltd", "InstallDate", "20260314", "EstimatedSize", 2048));
                Assert(e.Name == "Example App" && e.Version == "1.2.3" && e.Publisher == "Sample Ltd");
                Assert(e.InstallDate == new DateTime(2026, 3, 14) && e.SizeKb == 2048 && e.TypeText == "64-bit");
            });
            Run("Missing optional fields give empty values", () =>
            {
                var e = One(R(EntrySource.Machine32, "Bare"));
                Assert(e.Version == "" && e.Publisher == "" && e.InstallDate == null && e.SizeKb == null && e.TypeText == "32-bit");
            });
            Run("Type labels", () =>
            {
                Assert(E("a", s: EntrySource.User).TypeText == "Per-user");
                Assert(E("a", s: EntrySource.User32).TypeText == "Per-user 32-bit");
            });
            Run("Dates: only real yyyyMMdd dates are accepted", () =>
            {
                Assert(SoftwareParser.ParseDate("20240229") == new DateTime(2024, 2, 29));
                foreach (var bad in new[] { null, "", "2024", "20230229", "20261301", "2026-03-14", "14032026", "00000000", "19700101", "2026031", "202603145", "abcdefgh", " 2026031" })
                    Assert(SoftwareParser.ParseDate(bad) == null, "accepted: " + (bad ?? "null"));
            });
            Run("Size: DWORD as int, large unsigned value, text, zero, negative text, junk", () =>
            {
                Assert(One(R(EntrySource.Machine64, "a", "EstimatedSize", 100)).SizeKb == 100);
                Assert(One(R(EntrySource.Machine64, "a", "EstimatedSize", -1)).SizeKb == 4294967295L);
                Assert(One(R(EntrySource.Machine64, "a", "EstimatedSize", "300")).SizeKb == 300);
                Assert(One(R(EntrySource.Machine64, "a", "EstimatedSize", 0)).SizeKb == null);
                Assert(One(R(EntrySource.Machine64, "a", "EstimatedSize", "-5")).SizeKb == null);
                Assert(One(R(EntrySource.Machine64, "a", "EstimatedSize", "big")).SizeKb == null);
            });
            Run("Hidden: no name, blank name", () =>
            {
                Assert(One(R(EntrySource.Machine64, null)) == null);
                Assert(One(R(EntrySource.Machine64, "   ")) == null);
            });
            Run("Hidden: SystemComponent=1 (int or text); 0 stays visible", () =>
            {
                Assert(One(R(EntrySource.Machine64, "a", "SystemComponent", 1)) == null);
                Assert(One(R(EntrySource.Machine64, "a", "SystemComponent", "1")) == null);
                Assert(One(R(EntrySource.Machine64, "a", "SystemComponent", 0)) != null);
            });
            Run("Hidden: ParentKeyName set (updates); empty stays visible", () =>
            {
                Assert(One(R(EntrySource.Machine64, "a", "ParentKeyName", "OperatingSystem")) == null);
                Assert(One(R(EntrySource.Machine64, "a", "ParentKeyName", "")) != null);
            });
            Run("Hidden: ReleaseType Update / Hotfix / Security Update (any case); others visible", () =>
            {
                foreach (var t in new[] { "Update", "hotfix", "Security Update", "SECURITY UPDATE" })
                    Assert(One(R(EntrySource.Machine64, "a", "ReleaseType", t)) == null, t);
                Assert(One(R(EntrySource.Machine64, "a", "ReleaseType", "Application")) != null);
            });
            Run("Control characters in text become spaces", () =>
                Assert(One(R(EntrySource.Machine64, "a\tb\r\nc")).Name == "a b  c"));
            Run("Load removes exact duplicates across views, keeps the 64-bit one", () =>
            {
                var f = new Fake();
                f.Items.Add(R(EntrySource.Machine32, "Same", "DisplayVersion", "1", "EstimatedSize", 10));
                f.Items.Add(R(EntrySource.Machine64, "same", "DisplayVersion", "1", "EstimatedSize", 10));
                f.Items.Add(R(EntrySource.User, "Same", "DisplayVersion", "1", "EstimatedSize", 10));
                var l = SoftwareParser.Load(f);
                Assert(l.Count == 1 && l[0].Source == EntrySource.Machine64);
            });
            Run("Load keeps entries that differ (version, size, publisher, date)", () =>
            {
                var f = new Fake();
                f.Items.Add(R(EntrySource.Machine64, "Rt", "DisplayVersion", "8.0.1"));
                f.Items.Add(R(EntrySource.Machine32, "Rt", "DisplayVersion", "8.0.2"));
                f.Items.Add(R(EntrySource.Machine64, "Rt", "DisplayVersion", "8.0.1", "EstimatedSize", 5));
                f.Items.Add(R(EntrySource.Machine64, "Rt", "DisplayVersion", "8.0.1", "Publisher", "X"));
                f.Items.Add(R(EntrySource.Machine64, "Rt", "DisplayVersion", "8.0.1", "InstallDate", "20260101"));
                Assert(SoftwareParser.Load(f).Count == 5);
            });
            Run("Load drops hidden entries and keeps the rest", () =>
            {
                var f = new Fake();
                f.Items.Add(R(EntrySource.Machine64, "Visible"));
                f.Items.Add(R(EntrySource.Machine64, "Hidden", "SystemComponent", 1));
                f.Items.Add(R(EntrySource.Machine64, null));
                f.Items.Add(R(EntrySource.User, "KB123", "ParentKeyName", "x"));
                var l = SoftwareParser.Load(f);
                Assert(l.Count == 1 && l[0].Name == "Visible");
            });
            Run("Load with an empty registry gives an empty list", () => Assert(SoftwareParser.Load(new Fake()).Count == 0));

            // ---- search ----
            var data = new List<SoftwareEntry> { E("Example Photo Editor", "3.2", "Sample Imaging"), E("Example Archive", "7.04", "Sample Tools"), E("Other", "1.0", "Imaging Co") };
            Run("Search matches name, publisher and version, any case", () =>
            {
                Assert(SoftwareQuery.Filter(data, "photo").Count == 1);
                Assert(SoftwareQuery.Filter(data, "IMAGING").Count == 2);
                Assert(SoftwareQuery.Filter(data, "7.04").Count == 1);
            });
            Run("Search: every word must match; empty or blank shows all; no match gives none", () =>
            {
                Assert(SoftwareQuery.Filter(data, "example imaging").Count == 1);
                Assert(SoftwareQuery.Filter(data, "").Count == 3 && SoftwareQuery.Filter(data, null).Count == 3 && SoftwareQuery.Filter(data, "   ").Count == 3);
                Assert(SoftwareQuery.Filter(data, "zzz").Count == 0);
            });
            Run("Search treats special characters as plain text", () =>
                Assert(SoftwareQuery.Filter(new List<SoftwareEntry> { E("C++ (x86) [a]") }, "++ (x86) [").Count == 1));

            // ---- sort ----
            Run("Sort by name both ways, case-insensitive", () =>
            {
                var l = new List<SoftwareEntry> { E("b"), E("A"), E("c") };
                Assert(string.Join("", SoftwareQuery.Sort(l, SortColumn.Name, true).Select(x => x.Name)) == "Abc");
                Assert(string.Join("", SoftwareQuery.Sort(l, SortColumn.Name, false).Select(x => x.Name)) == "cbA");
            });
            Run("Sort versions numerically (1.9 < 1.10), 1.0 equals 1.0.0", () =>
            {
                Assert(SoftwareQuery.CompareVersions("1.9", "1.10") < 0);
                Assert(SoftwareQuery.CompareVersions("1.0", "1.0.0") == 0);
                Assert(SoftwareQuery.CompareVersions("2", "1.99") > 0);
                var l = new List<SoftwareEntry> { E("a", "1.10"), E("b", "1.9"), E("c", "") };
                Assert(string.Join("", SoftwareQuery.Sort(l, SortColumn.Version, true).Select(x => x.Name)) == "cba");
            });
            Run("Sort by size and date: empty values are smallest", () =>
            {
                var l = new List<SoftwareEntry> { E("a", kb: 50), E("b"), E("c", kb: 5) };
                Assert(string.Join("", SoftwareQuery.Sort(l, SortColumn.Size, true).Select(x => x.Name)) == "bca");
                Assert(string.Join("", SoftwareQuery.Sort(l, SortColumn.Size, false).Select(x => x.Name)) == "acb");
                var d = new List<SoftwareEntry> { E("a", d: new DateTime(2026, 1, 1)), E("b", d: new DateTime(2025, 1, 1)), E("c") };
                Assert(string.Join("", SoftwareQuery.Sort(d, SortColumn.InstallDate, true).Select(x => x.Name)) == "cba");
            });
            Run("Sort by publisher and type; ties fall back to name", () =>
            {
                var l = new List<SoftwareEntry> { E("z", pub: "P"), E("y", pub: "P"), E("x", pub: "A") };
                Assert(string.Join("", SoftwareQuery.Sort(l, SortColumn.Publisher, true).Select(x => x.Name)) == "xyz");
                var t = new List<SoftwareEntry> { E("a", s: EntrySource.User), E("b", s: EntrySource.Machine64) };
                Assert(SoftwareQuery.Sort(t, SortColumn.Type, true)[0].Name == "b");
            });
            Run("Sorting does not change the input list", () =>
            {
                var l = new List<SoftwareEntry> { E("b"), E("a") };
                SoftwareQuery.Sort(l, SortColumn.Name, true);
                Assert(l[0].Name == "b");
            });

            // ---- totals and formatting ----
            Run("Total size ignores programs without a size", () =>
                Assert(SoftwareQuery.TotalSizeKb(new[] { E("a", kb: 10), E("b"), E("c", kb: 5) }) == 15 && SoftwareQuery.TotalSizeKb(new SoftwareEntry[0]) == 0));
            Run("Total does not overflow 32 bits", () =>
                Assert(SoftwareQuery.TotalSizeKb(new[] { E("a", kb: 4000000000), E("b", kb: 4000000000) }) == 8000000000));
            Run("Size text", () =>
            {
                Assert(SoftwareQuery.FormatSize(null) == "" && SoftwareQuery.FormatSize(5) == "5 KB");
                Assert(SoftwareQuery.FormatSize(1536) == "1.5 MB" && SoftwareQuery.FormatSize(1048576) == "1 GB" && SoftwareQuery.FormatSize(1572864) == "1.5 GB");
            });
            Run("Count text", () =>
            {
                Assert(SoftwareQuery.CountText(1, 1, 1536).StartsWith("1 program. Total size: 1.5 MB"));
                Assert(SoftwareQuery.CountText(2, 9, 0).StartsWith("2 programs shown of 9."));
            });

            // ---- export ----
            Run("CSV: formula injection is guarded for = + - @ tab and CR", () =>
            {
                foreach (var s in new[] { "=1+1", "+1", "-1", "@SUM(A1)", "\tx", "\rx" })
                    Assert(ReportWriter.GuardCell(s) == "'" + s, s);
                Assert(ReportWriter.GuardCell("Normal") == "Normal" && ReportWriter.GuardCell("") == "" && ReportWriter.GuardCell(null) == "");
                Assert(ReportWriter.GuardCell("a=b") == "a=b");
            });
            Run("CSV: header, quoting, guarded cells in every text column, numbers raw", () =>
            {
                var csv = ReportWriter.Csv(new[] { E("=cmd|x", "-1", "@Pub, \"Inc\"", 42, new DateTime(2026, 2, 3), EntrySource.User) });
                var lines = csv.Split(new[] { "\r\n" }, StringSplitOptions.None);
                Assert(lines[0] == "Name,Version,Publisher,Install date,Size (KB),Type");
                Assert(lines[1] == "'=cmd|x,'-1,\"'@Pub, \"\"Inc\"\"\",2026-02-03,42,Per-user", lines[1]);
            });
            Run("CSV: embedded line breaks stay in one quoted cell", () =>
                Assert(ReportWriter.CsvCell("a\nb") == "\"a\nb\""));
            Run("HTML report: text is escaped", () =>
            {
                var h = ReportWriter.Html(new[] { E("<script>alert(1)</script> & co", "1", "\"P\"") }, new DateTime(2026, 12, 21, 10, 5, 0));
                Assert(!h.Contains("<script>") && h.Contains("&lt;script&gt;") && h.Contains("&amp; co") && h.Contains("2026-12-21 10:05") && h.Contains("charset=\"utf-8\""));
            });
            Run("Text report lists each program with details", () =>
            {
                var t = ReportWriter.Text(new[] { E("App", "2.0", "Pub", 2048, new DateTime(2026, 1, 2)) }, new DateTime(2026, 1, 1));
                Assert(t.Contains("App  (version 2.0; Pub; installed 2026-01-02; 2 MB; 64-bit)") && t.Contains("1 program."));
            });
            Run("Empty export still has a header", () =>
            {
                Assert(ReportWriter.Csv(new SoftwareEntry[0]) == "Name,Version,Publisher,Install date,Size (KB),Type\r\n");
                Assert(ReportWriter.Html(new SoftwareEntry[0], DateTime.Now).Contains("0 programs"));
            });
            Run("Sample data is made up, unique and has the names used in screenshots", () =>
            {
                var s = SampleData.Rows();
                Assert(s.Count >= 10 && s.All(x => x.Name.StartsWith("Example ")) && s.Select(x => x.Name).Distinct().Count() == s.Count);
                Assert(s.Any(x => x.Name == "Example Photo Editor 3.2"));
            });

            if (args.Contains("--live")) Live();
            Console.WriteLine($"{_passed} passed, {Failures.Count} failed");
            foreach (var f in Failures) Console.WriteLine("  FAILED: " + f);
            return Failures.Count == 0 ? 0 : 1;
        }

        /// <summary>Reads the real registry. Prints counts only, never names.</summary>
        private static void Live()
        {
            Run("LIVE: raw Uninstall keys are read from the real registry", () =>
            {
                var raw = new RegistryReader().ReadAll().ToList();
                Console.WriteLine("       raw keys: " + raw.Count + " (64-bit " + raw.Count(r => r.Source == EntrySource.Machine64) + ", 32-bit " +
                    raw.Count(r => r.Source == EntrySource.Machine32) + ", per-user " + raw.Count(r => r.Source == EntrySource.User || r.Source == EntrySource.User32) + ")");
                Assert(raw.Count > 0);
            });
            Run("LIVE: parsed list is sane (names set, no hidden types, no duplicates, valid dates)", () =>
            {
                var rd = new RegistryReader();
                var raw = rd.ReadAll().ToList();
                var list = SoftwareParser.Load(rd);
                Console.WriteLine("       shown: " + list.Count + ", hidden or duplicate: " + (raw.Count - list.Count) +
                    ", with size: " + list.Count(x => x.SizeKb.HasValue) + ", with date: " + list.Count(x => x.InstallDate.HasValue) +
                    ", with publisher: " + list.Count(x => x.Publisher.Length > 0));
                Assert(list.Count > 0 && list.Count <= raw.Count);
                Assert(list.All(x => x.Name.Length > 0));
                Assert(list.Select(x => x.Name + "|" + x.Version + "|" + x.Publisher + "|" + x.InstallDate + "|" + x.SizeKb).Distinct(StringComparer.OrdinalIgnoreCase).Count() == list.Count);
                Assert(list.All(x => !x.InstallDate.HasValue || x.InstallDate.Value <= DateTime.Now.AddDays(2)));
            });
            Run("LIVE: sorting, searching and exporting the real list works", () =>
            {
                var list = SoftwareParser.Load(new RegistryReader());
                foreach (SortColumn c in Enum.GetValues(typeof(SortColumn)))
                {
                    Assert(SoftwareQuery.Sort(list, c, true).Count == list.Count);
                    Assert(SoftwareQuery.Sort(list, c, false).Count == list.Count);
                }
                var csv = ReportWriter.Csv(list);
                Assert(csv.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Length >= list.Count + 1);
                Assert(ReportWriter.Html(list, DateTime.Now).Length > 0 && ReportWriter.Text(list, DateTime.Now).Length > 0);
                Console.WriteLine("       total size: " + SoftwareQuery.FormatSize(SoftwareQuery.TotalSizeKb(list)));
            });
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("  ok   " + name);
            }
            catch (Exception ex)
            {
                Failures.Add(name + ": " + ex.Message);
                Console.WriteLine("  FAIL " + name + ": " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message = "assertion failed")
        {
            if (!condition) throw new Exception(message);
        }
    }
}
