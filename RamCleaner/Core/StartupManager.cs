using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace RamCleaner.Core
{
    public static class StartupManager
    {
        private const string RunRegistryKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string EntryName = "RamCleaner";
        private const string TaskName = "RamCleaner";

        /// <summary>
        /// Configures Windows logon startup. Prefers Task Scheduler with HIGHEST privileges
        /// so the elevated app can start silently in the tray without a UAC prompt.
        /// Falls back to HKCU Run registry key if Task Scheduler is unavailable.
        /// </summary>
        public static void Apply(bool enable)
        {
            string? exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;

            if (enable)
            {
                if (string.IsNullOrEmpty(exePath)) return;

                string command = $"\"{exePath}\" --autostart";
                if (RunSchtasks($"/Create /F /SC ONLOGON /RL HIGHEST /TN \"{TaskName}\" /TR \"{command}\""))
                {
                    // Clean up legacy Run registry value to prevent duplicate launches
                    RemoveRegistryEntry();
                    return;
                }

                // Fallback: register in HKCU Run key
                SetRegistryEntry(command);
            }
            else
            {
                RunSchtasks($"/Delete /F /TN \"{TaskName}\"");
                RemoveRegistryEntry();
            }
        }

        private static bool RunSchtasks(string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var process = Process.Start(startInfo);
                if (process == null) return false;

                if (!process.WaitForExit(5000))
                {
                    try { process.Kill(entireProcessTree: true); } catch { }
                    return false;
                }

                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private static void SetRegistryEntry(string command)
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryKeyPath, writable: true);
                key?.SetValue(EntryName, command, RegistryValueKind.String);
            }
            catch
            {
                // Ignore restricted registry policy errors
            }
        }

        private static void RemoveRegistryEntry()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryKeyPath, writable: true);
                key?.DeleteValue(EntryName, throwOnMissingValue: false);
            }
            catch
            {
                // Ignore restricted registry policy errors
            }
        }
    }
}
