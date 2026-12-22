using System.Collections.Generic;
using InstalledSoftware.Core;
using Microsoft.Win32;

namespace InstalledSoftware.Sys
{
    /// <summary>Reads the Uninstall keys with read-only access. Missing keys are skipped.</summary>
    public sealed class RegistryReader : IRegistryReader
    {
        private const string Path = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string Path32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

        public IEnumerable<RawEntry> ReadAll()
        {
            var result = new List<RawEntry>();
            Read(result, RegistryHive.LocalMachine, RegistryView.Registry64, Path, EntrySource.Machine64);
            Read(result, RegistryHive.LocalMachine, RegistryView.Registry64, Path32, EntrySource.Machine32);
            Read(result, RegistryHive.CurrentUser, RegistryView.Registry64, Path, EntrySource.User);
            Read(result, RegistryHive.CurrentUser, RegistryView.Registry64, Path32, EntrySource.User32);
            return result;
        }

        private static void Read(List<RawEntry> into, RegistryHive hive, RegistryView view, string path, EntrySource source)
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (var root = baseKey.OpenSubKey(path, false))
                {
                    if (root == null) return;
                    foreach (var name in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (var key = root.OpenSubKey(name, false))
                            {
                                if (key == null) continue;
                                var raw = new RawEntry { KeyName = name, Source = source };
                                foreach (var v in new[] { "DisplayName", "DisplayVersion", "Publisher", "InstallDate", "EstimatedSize", "SystemComponent", "ParentKeyName", "ReleaseType" })
                                {
                                    var kind = SafeKind(key, v);
                                    if (kind == RegistryValueKind.DWord || kind == RegistryValueKind.QWord || kind == RegistryValueKind.String || kind == RegistryValueKind.ExpandString)
                                    {
                                        var value = key.GetValue(v, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                                        if (value != null) raw.Values[v] = value;
                                    }
                                }
                                into.Add(raw);
                            }
                        }
                        catch (System.Exception ex) when (ex is System.Security.SecurityException || ex is System.UnauthorizedAccessException || ex is System.IO.IOException)
                        {
                            // One unreadable program must not hide the rest.
                        }
                    }
                }
            }
            catch (System.Exception ex) when (ex is System.Security.SecurityException || ex is System.UnauthorizedAccessException || ex is System.IO.IOException)
            {
            }
        }

        private static RegistryValueKind SafeKind(RegistryKey key, string name)
        {
            try { return key.GetValueKind(name); }
            catch (System.IO.IOException) { return RegistryValueKind.Unknown; }
        }
    }
}