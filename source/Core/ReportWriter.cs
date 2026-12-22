using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace InstalledSoftware.Core
{
    public static class ReportWriter
    {
        public static readonly string[] Headers = { "Name", "Version", "Publisher", "Install date", "Size (KB)", "Type" };

        /// <summary>
        /// Cells that start with = + - @ (or a tab / carriage return) could run as a formula when the CSV is opened
        /// in a spreadsheet, so they get a leading apostrophe.
        /// </summary>
        public static string GuardCell(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var c = s[0];
            return c == '=' || c == '+' || c == '-' || c == '@' || c == '\t' || c == '\r' ? "'" + s : s;
        }

        public static string CsvCell(string s)
        {
            s = GuardCell(s);
            return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        public static string Csv(IEnumerable<SoftwareEntry> rows)
        {
            var sb = new StringBuilder();
            sb.Append(string.Join(",", Headers)).Append("\r\n");
            foreach (var r in rows)
            {
                sb.Append(CsvCell(r.Name)).Append(',')
                  .Append(CsvCell(r.Version)).Append(',')
                  .Append(CsvCell(r.Publisher)).Append(',')
                  .Append(SoftwareQuery.FormatDate(r.InstallDate)).Append(',')
                  .Append(r.SizeKb.HasValue ? r.SizeKb.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "").Append(',')
                  .Append(CsvCell(r.TypeText)).Append("\r\n");
            }
            return sb.ToString();
        }

        public static string Html(IEnumerable<SoftwareEntry> rows, DateTime generated)
        {
            var list = new List<SoftwareEntry>(rows);
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html>\r\n<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Installed software</title>\r\n");
            sb.Append("<style>body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#1f2933}table{border-collapse:collapse}" +
                      "th,td{border:1px solid #cbd2d9;padding:4px 10px;text-align:left}th{background:#f0f4f8}td.n{text-align:right}</style></head><body>\r\n");
            sb.Append("<h1>Installed software</h1>\r\n<p>").Append(list.Count).Append(list.Count == 1 ? " program" : " programs")
              .Append(". Total size: ").Append(E(SoftwareQuery.FormatSize(SoftwareQuery.TotalSizeKb(list))))
              .Append(" (only programs that state a size are counted). Created ")
              .Append(generated.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)).Append(".</p>\r\n<table>\r\n<tr>");
            foreach (var h in new[] { "Name", "Version", "Publisher", "Install date", "Size", "Type" }) sb.Append("<th>").Append(h).Append("</th>");
            sb.Append("</tr>\r\n");
            foreach (var r in list)
            {
                sb.Append("<tr><td>").Append(E(r.Name)).Append("</td><td>").Append(E(r.Version)).Append("</td><td>").Append(E(r.Publisher))
                  .Append("</td><td>").Append(SoftwareQuery.FormatDate(r.InstallDate)).Append("</td><td class=\"n\">")
                  .Append(E(SoftwareQuery.FormatSize(r.SizeKb))).Append("</td><td>").Append(E(r.TypeText)).Append("</td></tr>\r\n");
            }
            sb.Append("</table>\r\n</body></html>\r\n");
            return sb.ToString();
        }

        public static string Text(IEnumerable<SoftwareEntry> rows, DateTime generated)
        {
            var list = new List<SoftwareEntry>(rows);
            var sb = new StringBuilder();
            sb.Append("Installed software\r\n").Append(list.Count).Append(list.Count == 1 ? " program" : " programs")
              .Append(". Total size: ").Append(SoftwareQuery.FormatSize(SoftwareQuery.TotalSizeKb(list)))
              .Append(". Created ").Append(generated.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)).Append(".\r\n\r\n");
            foreach (var r in list)
            {
                sb.Append(r.Name);
                var parts = new List<string>();
                if (r.Version.Length > 0) parts.Add("version " + r.Version);
                if (r.Publisher.Length > 0) parts.Add(r.Publisher);
                if (r.InstallDate.HasValue) parts.Add("installed " + SoftwareQuery.FormatDate(r.InstallDate));
                if (r.SizeKb.HasValue) parts.Add(SoftwareQuery.FormatSize(r.SizeKb));
                parts.Add(r.TypeText);
                sb.Append("  (").Append(string.Join("; ", parts)).Append(")\r\n");
            }
            return sb.ToString();
        }

        private static string E(string s) => WebUtility.HtmlEncode(s ?? "");
    }
}