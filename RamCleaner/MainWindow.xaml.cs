using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using RamCleaner.Core;

namespace RamCleaner
{
    public partial class MainWindow : Window
    {
        private const string RunRegistryKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string RunRegistryValueName = "RamCleaner";
        private static readonly TimeSpan ThresholdFlushCooldown = TimeSpan.FromSeconds(60);

        private readonly DispatcherTimer _monitorTimer;
        private DateTime _lastIntervalFlushUtc = DateTime.UtcNow;
        private DateTime _lastThresholdFlushUtc = DateTime.MinValue;
        private SettingsData _settings;
        private readonly ObservableCollection<string> _excludedProcesses = new();

        public MainWindow()
        {
            InitializeComponent();

            // Set up tray icon safely from resource pack URI or executable fallback
            try
            {
                using var iconStream = Application.GetResourceStream(new Uri("pack://application:,,,/app.ico"))?.Stream;
                if (iconStream != null)
                {
                    TrayIcon.Icon = new System.Drawing.Icon(iconStream);
                }
            }
            catch
            {
                var exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                {
                    TrayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                }
            }

            TrayIcon.Visibility = Visibility.Visible;

            _settings = AppSettings.Load();
            LoadSettingsToUi();

            // Auto-hide when launched on Windows startup (--autostart) or when Start Minimized is enabled
            Loaded += (s, e) =>
            {
                string[] args = Environment.GetCommandLineArgs();
                bool isAutoStart = args.Any(a => a.Equals("--autostart", StringComparison.OrdinalIgnoreCase));

                if (isAutoStart || _settings.StartMinimized)
                {
                    Hide();
                }
                else
                {
                    Show();
                    WindowState = WindowState.Normal;
                    Activate();
                }
            };

            // Set up background monitoring loop running every 1 second
            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
            _monitorTimer.Start();
        }

        private void LoadSettingsToUi()
        {
            ChkStartWindows.IsChecked = _settings.StartWithWindows;
            ChkStartMinimized.IsChecked = _settings.StartMinimized;
            ChkThreshold.IsChecked = _settings.AutoFlushThresholdEnabled;
            SliderThreshold.Value = _settings.ThresholdPercent;
            ChkInterval.IsChecked = _settings.AutoFlushIntervalEnabled;

            CmbInterval.SelectedIndex = _settings.IntervalMinutes switch
            {
                15 => 0,
                30 => 1,
                60 => 2,
                120 => 3,
                _ => 1
            };

            _excludedProcesses.Clear();
            foreach (var proc in _settings.ExcludedProcesses)
            {
                _excludedProcesses.Add(proc);
            }
            LstExclusions.ItemsSource = _excludedProcesses;
        }

        private void SaveUiToSettings()
        {
            _settings.StartWithWindows = ChkStartWindows.IsChecked == true;
            _settings.StartMinimized = ChkStartMinimized.IsChecked == true;
            _settings.AutoFlushThresholdEnabled = ChkThreshold.IsChecked == true;
            _settings.ThresholdPercent = (int)SliderThreshold.Value;
            _settings.AutoFlushIntervalEnabled = ChkInterval.IsChecked == true;

            _settings.IntervalMinutes = CmbInterval.SelectedIndex switch
            {
                0 => 15,
                1 => 30,
                2 => 60,
                3 => 120,
                _ => 30
            };

            _settings.ExcludedProcesses = _excludedProcesses.ToList();
            AppSettings.Save(_settings);
            ApplyStartupRegistry(_settings.StartWithWindows);
        }

        private void ApplyStartupRegistry(bool enable)
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryKeyPath, writable: true);
                if (key == null) return;

                if (enable)
                {
                    string? exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        key.SetValue(RunRegistryValueName, $"\"{exePath}\" --autostart", RegistryValueKind.String);
                    }
                }
                else
                {
                    key.DeleteValue(RunRegistryValueName, throwOnMissingValue: false);
                }
            }
            catch
            {
                // Ignore registry access failures (e.g., restricted user policy)
            }
        }

        private bool IsExcludedProcessRunning(out string runningProcessName)
        {
            runningProcessName = string.Empty;
            if (_excludedProcesses.Count == 0) return false;

            Process[]? runningProcesses = null;
            try
            {
                runningProcesses = Process.GetProcesses();
                foreach (var exclusion in _excludedProcesses)
                {
                    string target = exclusion.Trim();
                    if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        target = Path.GetFileNameWithoutExtension(target);
                    }

                    for (int i = 0; i < runningProcesses.Length; i++)
                    {
                        try
                        {
                            if (string.Equals(runningProcesses[i].ProcessName, target, StringComparison.OrdinalIgnoreCase))
                            {
                                runningProcessName = exclusion;
                                return true;
                            }
                        }
                        catch
                        {
                            // Safely ignore permission/anti-cheat exceptions on protected processes
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                if (runningProcesses != null)
                {
                    foreach (var p in runningProcesses)
                    {
                        try { p.Dispose(); } catch { }
                    }
                }
            }

            return false;
        }

        private void MonitorTimer_Tick(object? sender, EventArgs e)
        {
            var memStatus = NativeMethods.MEMORYSTATUSEX.Create();
            if (NativeMethods.GlobalMemoryStatusEx(ref memStatus))
            {
                uint load = memStatus.dwMemoryLoad;
                double totalGb = memStatus.ullTotalPhys / (1024.0 * 1024 * 1024);
                double usedGb = (memStatus.ullTotalPhys - memStatus.ullAvailPhys) / (1024.0 * 1024 * 1024);

                PbMemory.Value = load;
                TxtMemoryUsage.Text = $"Memory Load: {load}%";
                TxtMemoryDetails.Text = $"{usedGb:0.0} GB / {totalGb:0.0} GB";

                // Pause auto-flush routines if an excluded game/app is active
                if (IsExcludedProcessRunning(out string runningExclusion))
                {
                    TxtStatus.Text = $"Status: PAUSED (Running: {runningExclusion})";
                    return;
                }

                DateTime nowUtc = DateTime.UtcNow;

                // Threshold-based auto-flush (with cooldown to avoid thrashing every second)
                if (ChkThreshold.IsChecked == true && load >= SliderThreshold.Value)
                {
                    if ((nowUtc - _lastThresholdFlushUtc) >= ThresholdFlushCooldown)
                    {
                        _lastThresholdFlushUtc = nowUtc;
                        bool ok = MemoryManager.FlushAll();
                        TxtStatus.Text = ok
                            ? $"Status: Auto-flushed at {DateTime.Now:HH:mm:ss} (>={SliderThreshold.Value}%)"
                            : $"Status: Auto-flush failed at {DateTime.Now:HH:mm:ss} (check Admin privileges)";
                    }
                }

                // Interval-based auto-flush
                if (ChkInterval.IsChecked == true)
                {
                    int intervalMinutes = CmbInterval.SelectedIndex switch
                    {
                        0 => 15,
                        1 => 30,
                        2 => 60,
                        3 => 120,
                        _ => 30
                    };

                    if ((nowUtc - _lastIntervalFlushUtc).TotalMinutes >= intervalMinutes)
                    {
                        _lastIntervalFlushUtc = nowUtc;
                        bool ok = MemoryManager.FlushAll();
                        TxtStatus.Text = ok
                            ? $"Status: Interval auto-flushed at {DateTime.Now:HH:mm:ss}"
                            : $"Status: Interval auto-flush failed at {DateTime.Now:HH:mm:ss} (check Admin privileges)";
                    }
                }
            }
        }

        // Exclusion List Handlers with Windows Explorer File Dialog Fallback
        private void BtnAddExclusion_Click(object sender, RoutedEventArgs e)
        {
            string typedApp = TxtNewProcess.Text?.Trim() ?? string.Empty;

            // 1. If text was entered into the TextBox, add it directly
            if (!string.IsNullOrWhiteSpace(typedApp))
            {
                AddProcessToExclusionList(typedApp);
                TxtNewProcess.Clear();
                return;
            }

            // 2. If TextBox is empty, open Windows Explorer to browse for an executable
            var openFileDialog = new OpenFileDialog
            {
                Title = "Select Game or Application Executable",
                Filter = "Executable Files (*.exe)|*.exe|All Files (*.*)|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string selectedFileName = Path.GetFileName(openFileDialog.FileName);
                AddProcessToExclusionList(selectedFileName);
            }
        }

        private void AddProcessToExclusionList(string processName)
        {
            processName = processName.Trim();
            if (string.IsNullOrEmpty(processName)) return;

            if (!processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                processName += ".exe";
            }

            if (processName.Equals(".exe", StringComparison.OrdinalIgnoreCase)) return;

            if (!_excludedProcesses.Contains(processName, StringComparer.OrdinalIgnoreCase))
            {
                _excludedProcesses.Add(processName);
                SaveUiToSettings();
            }
        }

        private void BtnRemoveExclusion_Click(object sender, RoutedEventArgs e)
        {
            if (LstExclusions.SelectedItem is string selected)
            {
                _excludedProcesses.Remove(selected);
                SaveUiToSettings();
            }
        }

        private void BtnSaveSettings_Click(object sender, RoutedEventArgs e)
        {
            SaveUiToSettings();
            TxtStatus.Text = $"Status: Settings saved at {DateTime.Now:HH:mm:ss}";
        }

        // Manual Flush Button Handlers
        private void UpdateFlushStatus(string successLabel, string failureLabel, bool succeeded)
        {
            TxtStatus.Text = succeeded
                ? $"Status: {successLabel} at {DateTime.Now:HH:mm:ss}"
                : $"Status: {failureLabel} (check Admin privileges)";
        }

        private void BtnWorkingSets_Click(object sender, RoutedEventArgs e)
        {
            UpdateFlushStatus("Flushed Working Sets", "Failed to flush Working Sets", MemoryManager.FlushWorkingSets());
        }

        private void BtnModified_Click(object sender, RoutedEventArgs e)
        {
            UpdateFlushStatus("Flushed Modified Page List", "Failed to flush Modified Page List", MemoryManager.FlushModifiedPageList());
        }

        private void BtnP0Standby_Click(object sender, RoutedEventArgs e)
        {
            UpdateFlushStatus("Cleared Priority-0 Standby List", "Failed to clear Priority-0 Standby List", MemoryManager.FlushPriority0StandbyList());
        }

        private void BtnStandby_Click(object sender, RoutedEventArgs e)
        {
            UpdateFlushStatus("Cleared Standby List", "Failed to clear Standby List", MemoryManager.FlushStandbyList());
        }

        private void BtnFlushAll_Click(object sender, RoutedEventArgs e)
        {
            UpdateFlushStatus("Completed Full Flush", "Full flush did not complete", MemoryManager.FlushAll());
        }

        // Window Lifecycle & System Tray Routing
        protected override void OnStateChanged(EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                Hide();
            }
            base.OnStateChanged(e);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // Minimize to tray instead of killing background memory monitoring
            e.Cancel = true;
            Hide();
        }

        private void TrayIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void MenuOpen_Click(object sender, RoutedEventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            SaveUiToSettings();
            _monitorTimer.Stop();
            TrayIcon.Dispose();
            Application.Current.Shutdown();
        }
    }
}