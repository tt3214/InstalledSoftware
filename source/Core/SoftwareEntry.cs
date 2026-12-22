using System;

namespace InstalledSoftware.Core
{
    /// <summary>Where an entry was found. Decides the "Type" column.</summary>
    public enum EntrySource
    {
        Machine64,   // HKLM\SOFTWARE\...\Uninstall
        Machine32,   // HKLM\SOFTWARE\WOW6432Node\...\Uninstall
        User,        // HKCU\SOFTWARE\...\Uninstall
        User32,      // HKCU\SOFTWARE\WOW6432Node\...\Uninstall
    }

    public sealed class SoftwareEntry
    {
        public string Name = "";
        public string Version = "";
        public string Publisher = "";
        public DateTime? InstallDate;
        /// <summary>EstimatedSize from the registry, in KB. Null when the program does not state one.</summary>
        public long? SizeKb;
        public EntrySource Source;

        public string TypeText
        {
            get
            {
                switch (Source)
                {
                    case EntrySource.Machine64: return "64-bit";
                    case EntrySource.Machine32: return "32-bit";
                    case EntrySource.User: return "Per-user";
                    default: return "Per-user 32-bit";
                }
            }
        }
    }

    /// <summary>One Uninstall subkey as read from the registry: its name and its values (strings or ints).</summary>
    public sealed class RawEntry
    {
        public string KeyName = "";
        public EntrySource Source;
        public System.Collections.Generic.Dictionary<string, object> Values =
            new System.Collections.Generic.Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The only thing the parser needs from Windows. Tests supply fake data.</summary>
    public interface IRegistryReader
    {
        System.Collections.Generic.IEnumerable<RawEntry> ReadAll();
    }
}