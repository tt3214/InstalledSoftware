using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using InstalledSoftware.Core;
using InstalledSoftware.Sys;
using WUH.Shared;

namespace InstalledSoftware.UI
{
    public sealed class MainForm : UtilityForm
    {
        private const string AppName = "Installed Software List";
        private static readonly string[] ColumnNames = { "Name", "Version", "Publisher", "Installed", "Size", "Type" };
        private readonly StatusPanel _status;
        private readonly TextBox _search;
        private readonly ThemedListView _list;
        private readonly Label _count;
        private readonly Button _csv;
        private readonly Button _report;
        private List<SoftwareEntry> _all = new List<SoftwareEntry>();
        private List<SoftwareEntry> _shown = new List<SoftwareEntry>();
        private SortColumn _sort = SortColumn.Name;
        private bool _ascending = true;

        public MainForm() : base(AppName, "See which programs are installed on this PC, and save the list.", 720)
        {
            _status = NewStatusPanel();
            _status.Visible = false;
            Root.Controls.Add(_status);

            Root.Controls.Add(FieldLabel("Search"));
            _search = new TextBox
            {
                Width = ContentWidth,
                Font = new Font("Segoe UI", 11f),
                BackColor = Theme.InputBackground,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, S(4), 0, S(4)),
                AccessibleName = "Search programs",
            };
            Root.Controls.Add(_search);
            Root.Controls.Add(HintLabel("Type part of a name, publisher or version. Click a column heading to sort."));

            _list = new ThemedListView(Theme)
            {
                Size = new Size(ContentWidth, S(300)),
                Margin = new Padding(0, S(2), 0, S(6)),
                AccessibleName = "Installed programs",
                ShowItemToolTips = true,
            };
            _list.Columns.Add(ColumnNames[0], S(190));
            _list.Columns.Add(ColumnNames[1], S(80));
            _list.Columns.Add(ColumnNames[2], S(150));
            _list.Columns.Add(ColumnNames[3], S(88));
            _list.Columns.Add(ColumnNames[4], S(80));
            _list.Columns.Add(ColumnNames[5], S(100));
            _list.ClientSizeChanged += (s, e) => FitLastColumn();
            _list.ColumnClick += (s, e) => SortBy((SortColumn)e.Column);
            Root.Controls.Add(_list);

            _count = new Label { AutoSize = true, MaximumSize = new Size(ContentWidth, 0), ForeColor = Theme.MutedText, Font = new Font("Segoe UI", 8.75f), Margin = new Padding(0, 0, 0, S(12)), UseMnemonic = false };
            Root.Controls.Add(_count);

            _csv = SecondaryButton("Save as CSV\u2026", 120);
            _report = SecondaryButton("Save report\u2026", 120);
            var settings = PrimaryButton("Open Apps settings", 160);
            var close = SecondaryButton("Close");
            Root.Controls.Add(ButtonRow(close, settings, _report, _csv));
            Root.Controls.Add(FooterLabel(
                "Version " + Version + "  \u00B7  Read-only: this tool cannot uninstall anything. Use Open Apps settings to remove a program. " +
                "Nothing is installed or sent over the internet."));

            _search.TextChanged += (s, e) => Apply();
            settings.Click += (s, e) => OpenSettings();
            _csv.Click += (s, e) => Export(false);
            _report.Click += (s, e) => Export(true);
            close.Click += (s, e) => Close();
            CancelButton = close;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Reload();
            _search.Focus();
        }

        private void Reload()
        {
            try
            {
                _all = Environment.GetEnvironmentVariable("WUH_SAMPLE") != null
                    ? SampleData.Rows()
                    : SoftwareParser.Load(new RegistryReader());
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                ShowStatus(StatusKind.Error, "Windows would not let this tool read the list of programs.", ex.Message);
                return;
            }
            Apply();
        }

        /// <summary>Gives the last column exactly the space left, so no horizontal scroll bar appears.</summary>
        private void FitLastColumn()
        {
            if (!_list.IsHandleCreated) return;
            var used = 0;
            for (var i = 0; i < _list.Columns.Count - 1; i++) used += _list.Columns[i].Width;
            _list.Columns[_list.Columns.Count - 1].Width = Math.Max(S(60), _list.ClientSize.Width - used);
        }

        private void ShowStatus(StatusKind kind, string message, string detail = null)
        {
            _status.Show(kind, message, detail);
            _status.Visible = true;
        }

        private void SortBy(SortColumn column)
        {
            if (_sort == column) _ascending = !_ascending;
            else { _sort = column; _ascending = column != SortColumn.Size && column != SortColumn.InstallDate; }
            Apply();
        }

        private void Apply()
        {
            _shown = SoftwareQuery.Sort(SoftwareQuery.Filter(_all, _search.Text), _sort, _ascending);
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var r in _shown)
            {
                var item = new ListViewItem(r.Name) { ToolTipText = r.Name };
                item.SubItems.Add(r.Version);
                item.SubItems.Add(r.Publisher);
                item.SubItems.Add(SoftwareQuery.FormatDate(r.InstallDate));
                item.SubItems.Add(SoftwareQuery.FormatSize(r.SizeKb));
                item.SubItems.Add(r.TypeText);
                _list.Items.Add(item);
            }
            for (var i = 0; i < _list.Columns.Count; i++)
                _list.Columns[i].Text = ColumnNames[i] + (i == (int)_sort ? (_ascending ? " \u25B2" : " \u25BC") : "");
            _list.EndUpdate();
            FitLastColumn();
            _count.Text = SoftwareQuery.CountText(_shown.Count, _all.Count, SoftwareQuery.TotalSizeKb(_shown));
            _csv.Enabled = _report.Enabled = _shown.Count > 0;
            if (_all.Count == 0) ShowStatus(StatusKind.Info, "No installed programs were found.");
            else if (_shown.Count == 0) ShowStatus(StatusKind.Info, "No program matches your search.");
            else _status.Visible = false;
        }

        private void OpenSettings()
        {
            try { Process.Start(new ProcessStartInfo("ms-settings:appsfeatures") { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
                ShowStatus(StatusKind.Error, "Windows could not open the Apps settings.", "Open Settings, then Apps, then Installed apps.");
            }
        }

        /// <summary>Saves what is currently shown (after search and sort). Only runs when the user clicks and picks a file.</summary>
        private void Export(bool report)
        {
            using (var dlg = new SaveFileDialog
            {
                Title = report ? "Save report" : "Save as CSV",
                Filter = report ? "Web page (*.html)|*.html|Text file (*.txt)|*.txt" : "CSV file (*.csv)|*.csv",
                FileName = "installed-software",
                OverwritePrompt = true,
                AddExtension = true,
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text;
                    if (!report) text = ReportWriter.Csv(_shown);
                    else if (dlg.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) text = ReportWriter.Text(_shown, DateTime.Now);
                    else text = ReportWriter.Html(_shown, DateTime.Now);
                    File.WriteAllText(dlg.FileName, text, new UTF8Encoding(true));
                    ShowStatus(StatusKind.Success, "Saved " + _shown.Count + (_shown.Count == 1 ? " program" : " programs") + ".", dlg.FileName);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    ShowStatus(StatusKind.Error, "The file could not be saved.", ex.Message);
                }
            }
        }
    }
}