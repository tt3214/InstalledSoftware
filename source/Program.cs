using System;
using InstalledSoftware.UI;
using WUH.Shared;

namespace InstalledSoftware
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args) => UtilityForm.RunApp("Installed Software List", () => new MainForm());
    }
}