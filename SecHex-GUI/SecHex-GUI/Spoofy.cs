using Microsoft.Win32;
using MetroFramework.Controls;
using Siticone.Desktop.UI.WinForms;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Media;
using System.Security;
using System.Text;
using System.Text.Json;

namespace SecHex_GUI
{
    public partial class Spoofy : MetroFramework.Forms.MetroForm
    {
        private bool isAnimationRunning = false;
        private int animationVersion = 0;
        private readonly SemaphoreSlim notificationLock = new SemaphoreSlim(1, 1);

        public Spoofy()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
        }


        private async void AnimateButtonsBorderColor(params SiticoneButton[] buttons)
        {
            if (isAnimationRunning)
                return;

            isAnimationRunning = true;
            int version = ++animationVersion;

            float hue = 0;
            float saturation = 1;
            float value = 1;
            int animationDuration = 500;
            int animationSteps = 100;
            float colorSpeed = 0.2f;

            try
            {
                while (isAnimationRunning && version == animationVersion)
                {
                    for (int i = 0; i <= animationSteps; i++)
                    {
                        if (!isAnimationRunning || version != animationVersion || IsDisposed)
                            return;

                        float progress = (float)i / animationSteps;
                        float currentHue = hue + progress * 360 * colorSpeed;
                        Color currentColor = ColorFromHsv(currentHue, saturation, value);

                        foreach (SiticoneButton button in buttons)
                        {
                            if (button.IsDisposed)
                                continue;
                            button.BorderThickness = 1;
                            button.BorderColor = currentColor;
                        }

                        await Task.Delay((int)(animationDuration / (animationSteps * colorSpeed)));
                    }

                    if (!isAnimationRunning || version != animationVersion)
                        break;

                    Color startColor = ColorFromHsv(hue + 360 * colorSpeed, saturation, value);
                    Color endColor = Color.Red;

                    for (int i = 0; i <= animationSteps; i++)
                    {
                        if (!isAnimationRunning || version != animationVersion || IsDisposed)
                            return;

                        float progress = (float)i / animationSteps;
                        Color currentColor = InterpolateColor(startColor, endColor, progress);

                        foreach (SiticoneButton button in buttons)
                        {
                            if (button.IsDisposed)
                                continue;
                            button.BorderThickness = 1;
                            button.BorderColor = currentColor;
                        }

                        await Task.Delay((int)(animationDuration / (animationSteps * colorSpeed)));
                    }
                }
            }
            finally
            {
                if (version == animationVersion)
                    isAnimationRunning = false;
            }
        }

        private Color ColorFromHsv(float hue, float saturation, float value)
        {
            hue = ((hue % 360f) + 360f) % 360f;
            int rgbMax = 255;
            float chroma = value * saturation;
            float huePrime = hue / 60f;
            float x = chroma * (1 - Math.Abs(huePrime % 2 - 1));
            float m = value - chroma;

            float red = 0, green = 0, blue = 0;

            if (huePrime >= 0 && huePrime < 1)
            {
                red = chroma;
                green = x;
            }
            else if (huePrime >= 1 && huePrime < 2)
            {
                red = x;
                green = chroma;
            }
            else if (huePrime >= 2 && huePrime < 3)
            {
                green = chroma;
                blue = x;
            }
            else if (huePrime >= 3 && huePrime < 4)
            {
                green = x;
                blue = chroma;
            }
            else if (huePrime >= 4 && huePrime < 5)
            {
                red = x;
                blue = chroma;
            }
            else if (huePrime >= 5 && huePrime < 6)
            {
                red = chroma;
                blue = x;
            }

            int r = (int)Math.Round((red + m) * rgbMax);
            int g = (int)Math.Round((green + m) * rgbMax);
            int b = (int)Math.Round((blue + m) * rgbMax);

            return Color.FromArgb(r, g, b);
        }

        private Color InterpolateColor(Color startColor, Color endColor, float progress)
        {
            int r = (int)(startColor.R + (endColor.R - startColor.R) * progress);
            int g = (int)(startColor.G + (endColor.G - startColor.G) * progress);
            int b = (int)(startColor.B + (endColor.B - startColor.B) * progress);

            return Color.FromArgb(r, g, b);
        }


        private void StopButtonAnimation(params SiticoneButton[] buttons)
        {
            isAnimationRunning = false;
            animationVersion++;

            foreach (SiticoneButton button in buttons)
            {
                if (button.IsDisposed)
                    continue;

                button.BorderThickness = 1;
                button.BorderColor = Color.White;
            }
        }

        private bool isAfricaToggleOn = false;
        private south_africa? WindowSouthAfrica;
        private logs? logWindow;

        private void OpenAfrica()
        {
            if (WindowSouthAfrica == null || WindowSouthAfrica.IsDisposed)
            {
                WindowSouthAfrica = new south_africa();
                WindowSouthAfrica.Show();
            }
            else
            {
                WindowSouthAfrica.Show();
            }
        }

        private void CloseAfrica()
        {
            if (WindowSouthAfrica != null && !WindowSouthAfrica.IsDisposed)
            {
                WindowSouthAfrica.Close();
                WindowSouthAfrica.Dispose();
                WindowSouthAfrica = null;
            }
        }

        private void OpenLogWindow()
        {
            if (logWindow == null || logWindow.IsDisposed)
            {
                logWindow = new logs();
                logWindow.Show();
            }
            else
            {
                logWindow.Show();
            }
        }

        private void CloseLogWindow()
        {
            if (logWindow != null && !logWindow.IsDisposed)
            {
                logWindow.Hide();
            }
        }

        private static readonly string DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecHex");
        private static string LogsDirectory => Path.Combine(DataDirectory, "Logs");
        private static string SnapshotPath => Path.Combine(DataDirectory, "Backup", "restore-snapshot.json");

        private void SaveLogs(string id, string logBefore, string logAfter)
        {
            Directory.CreateDirectory(LogsDirectory);

            DateTime now = DateTime.Now;
            string logFileName = Path.Combine(LogsDirectory, $"{now:yyyy-MM-dd_HH-mm-ss}.txt");
            string timestamp = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            string logEntryBefore = $"{timestamp}: ID {id} -  {logBefore} (Before)";
            string logEntryAfter = $"{timestamp}: ID {id} -  {logAfter} (After)";

            File.AppendAllText(logFileName, logEntryBefore + Environment.NewLine + logEntryAfter + Environment.NewLine);

            AppendLogEntryToWindow(logEntryBefore, logEntryAfter);
        }

        private sealed class RegistrySnapshot
        {
            public int Version { get; set; } = 1;
            public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
            public List<RegistrySnapshotEntry> Entries { get; set; } = new();
        }

        private sealed class RegistrySnapshotEntry
        {
            public string Hive { get; set; } = string.Empty;
            public string Path { get; set; } = string.Empty;
            public string ValueName { get; set; } = string.Empty;
            public bool Exists { get; set; }
            public RegistryValueKind Kind { get; set; } = RegistryValueKind.String;
            public string? Data { get; set; }
        }

        private static readonly HashSet<string> RunMruValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MRU0", "MRU1", "MRU2", "MRU3", "MRU4"
        };

        private static readonly HashSet<string> ScsiValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DeviceIdentifierPage", "Identifier", "InquiryData", "SerialNumber"
        };

        private static readonly Dictionary<string, HashSet<string>> FixedSnapshotValues =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "HwProfileGuid" },
                ["SOFTWARE\\Microsoft\\Cryptography"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MachineGuid" },
                ["SOFTWARE\\Microsoft\\SQMClient"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MachineId" },
                ["SYSTEM\\CurrentControlSet\\Control\\SystemInformation"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "BIOSReleaseDate" },
                ["SYSTEM\\CurrentControlSet\\Control\\Nsi\\{eb004a03-9b1a-11d4-9123-0050047759bc}\\26"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "VariableId" },
                ["HARDWARE\\DESCRIPTION\\System\\BIOS"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SystemSerialNumber" },
                ["SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ProductId" },
                ["SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    {
                        "ComputerName", "ActiveComputerName", "ComputerNamePhysicalDnsDomain"
                    },
                ["SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    {
                        "ComputerName", "ActiveComputerName", "ComputerNamePhysicalDnsDomain"
                    },
                ["SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters"] =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Hostname", "NV Hostname" }
            };

        private static bool IsSupportedSnapshotKind(RegistryValueKind kind)
        {
            return kind == RegistryValueKind.String ||
                   kind == RegistryValueKind.ExpandString ||
                   kind == RegistryValueKind.Binary ||
                   kind == RegistryValueKind.DWord ||
                   kind == RegistryValueKind.QWord ||
                   kind == RegistryValueKind.MultiString;
        }

        private static bool IsAllowedSnapshotEntry(RegistrySnapshotEntry? entry)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.Hive) ||
                string.IsNullOrWhiteSpace(entry.Path) || string.IsNullOrWhiteSpace(entry.ValueName))
                return false;

            string hive = entry.Hive.ToUpperInvariant();
            string path = entry.Path;

            if (hive == "HKCU")
            {
                return path.Equals("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\RunMRU",
                           StringComparison.OrdinalIgnoreCase)
                       && RunMruValues.Contains(entry.ValueName);
            }

            if (hive != "HKLM")
                return false;

            if (FixedSnapshotValues.TryGetValue(path, out HashSet<string>? allowedValues))
                return allowedValues.Contains(entry.ValueName);

            const string interfacesPrefix = "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\";
            if (path.StartsWith(interfacesPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string remainder = path.Substring(interfacesPrefix.Length);
                if (remainder.Length > 0 && !remainder.Contains('\\') &&
                    (entry.ValueName.Equals("Hostname", StringComparison.OrdinalIgnoreCase) ||
                     entry.ValueName.Equals("NV Hostname", StringComparison.OrdinalIgnoreCase)))
                    return true;
            }

            const string networkClassPrefix =
                "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}\\";
            if (path.StartsWith(networkClassPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string remainder = path.Substring(networkClassPrefix.Length);
                if (remainder.Length > 0 && !remainder.Contains('\\') &&
                    !remainder.Equals("Properties", StringComparison.OrdinalIgnoreCase) &&
                    entry.ValueName.Equals("NetworkAddress", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            const string scsiPrefix = "HARDWARE\\DEVICEMAP\\Scsi\\";
            if (path.StartsWith(scsiPrefix, StringComparison.OrdinalIgnoreCase) &&
                path.EndsWith("\\Target Id 0\\Logical Unit Id 0", StringComparison.OrdinalIgnoreCase) &&
                ScsiValues.Contains(entry.ValueName))
                return true;

            const string idePrefix = "SYSTEM\\CurrentControlSet\\Enum\\IDE\\";
            if (path.StartsWith(idePrefix, StringComparison.OrdinalIgnoreCase) &&
                path.Split('\\').Length == 6 &&
                entry.ValueName.Equals("SerialNumber", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        private void AddSnapshotValue(RegistrySnapshot snapshot, RegistryHive hive, string path, string valueName)
        {
            try
            {
                AddSnapshotValueCore(snapshot, hive, path, valueName);
            }
            catch (Exception ex)
            {
                throw new IOException($"Cannot read {hive}\\{path} [{valueName}]: {ex.Message}", ex);
            }
        }

        private void AddSnapshotValueCore(RegistrySnapshot snapshot, RegistryHive hive, string path, string valueName)
        {
            using RegistryKey? key = hive switch
            {
                RegistryHive.LocalMachine => Registry.LocalMachine.OpenSubKey(path),
                RegistryHive.CurrentUser => Registry.CurrentUser.OpenSubKey(path),
                _ => throw new ArgumentOutOfRangeException(nameof(hive), hive, "Unsupported registry hive.")
            };

            RegistrySnapshotEntry entry = new RegistrySnapshotEntry
            {
                Hive = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU",
                Path = path,
                ValueName = valueName
            };

            if (key == null || !key.GetValueNames().Contains(valueName, StringComparer.OrdinalIgnoreCase))
            {
                snapshot.Entries.Add(entry);
                return;
            }

            object? value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            entry.Exists = true;
            entry.Kind = key.GetValueKind(valueName);
            if (!IsSupportedSnapshotKind(entry.Kind))
                throw new InvalidDataException(
                    $"Unsupported registry value type '{entry.Kind}' for {hive}\\{path} [{valueName}].");

            entry.Data = SerializeRegistryValue(value, entry.Kind);
            snapshot.Entries.Add(entry);
        }

        private static string? SerializeRegistryValue(object? value, RegistryValueKind kind)
        {
            if (value == null)
                return null;

            return kind switch
            {
                RegistryValueKind.Binary => Convert.ToBase64String((byte[])value),
                RegistryValueKind.MultiString => JsonSerializer.Serialize((string[])value),
                RegistryValueKind.DWord => Convert.ToString(value, CultureInfo.InvariantCulture),
                RegistryValueKind.QWord => Convert.ToString(value, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
        }

        private static object? DeserializeRegistryValue(RegistrySnapshotEntry entry)
        {
            if (entry.Data == null)
                return null;

            return entry.Kind switch
            {
                RegistryValueKind.Binary => Convert.FromBase64String(entry.Data),
                RegistryValueKind.MultiString => JsonSerializer.Deserialize<string[]>(entry.Data) ?? Array.Empty<string>(),
                RegistryValueKind.DWord => int.Parse(entry.Data, CultureInfo.InvariantCulture),
                RegistryValueKind.QWord => long.Parse(entry.Data, CultureInfo.InvariantCulture),
                _ => entry.Data
            };
        }

        private void AddSnapshotValues(RegistrySnapshot snapshot, RegistryHive hive, string path, params string[] valueNames)
        {
            foreach (string valueName in valueNames)
                AddSnapshotValue(snapshot, hive, path, valueName);
        }

        private RegistrySnapshot BuildSnapshot()
        {
            RegistrySnapshot snapshot = new();

            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001", "HwProfileGuid");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SOFTWARE\\Microsoft\\Cryptography", "MachineGuid");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SOFTWARE\\Microsoft\\SQMClient", "MachineId");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SYSTEM\\CurrentControlSet\\Control\\SystemInformation", "BIOSReleaseDate");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SYSTEM\\CurrentControlSet\\Control\\Nsi\\{eb004a03-9b1a-11d4-9123-0050047759bc}\\26", "VariableId");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemSerialNumber");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "ProductId");

            foreach (string key in new[]
            {
                "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName",
                "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName"
            })
                AddSnapshotValues(snapshot, RegistryHive.LocalMachine, key,
                    "ComputerName", "ActiveComputerName", "ComputerNamePhysicalDnsDomain");
            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", "Hostname", "NV Hostname");

            using (RegistryKey? interfaces = Registry.LocalMachine.OpenSubKey(
                "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces"))
            {
                if (interfaces != null)
                {
                    foreach (string name in interfaces.GetSubKeyNames())
                        AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                            $"SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\{name}",
                            "Hostname", "NV Hostname");
                }
            }

            using (RegistryKey? adapters = Registry.LocalMachine.OpenSubKey(
                "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}"))
            {
                if (adapters != null)
                {
                    foreach (string name in adapters.GetSubKeyNames())
                    {
                        // SpoofMAC skips this protected, non-adapter key as well.
                        if (name.Equals("Properties", StringComparison.OrdinalIgnoreCase))
                            continue;
                        AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                            $"SYSTEM\\CurrentControlSet\\Control\\Class\\{{4d36e972-e325-11ce-bfc1-08002be10318}}\\{name}",
                            "NetworkAddress");
                    }
                }
            }

            using (RegistryKey? scsiPorts = Registry.LocalMachine.OpenSubKey("HARDWARE\\DEVICEMAP\\Scsi"))
            {
                if (scsiPorts != null)
                {
                    foreach (string port in scsiPorts.GetSubKeyNames())
                    {
                        using RegistryKey? buses = scsiPorts.OpenSubKey(port);
                        if (buses == null) continue;
                        foreach (string bus in buses.GetSubKeyNames())
                        {
                            string path = $"HARDWARE\\DEVICEMAP\\Scsi\\{port}\\{bus}\\Target Id 0\\Logical Unit Id 0";
                            AddSnapshotValues(snapshot, RegistryHive.LocalMachine, path,
                                "DeviceIdentifierPage", "Identifier", "InquiryData", "SerialNumber");
                        }
                    }
                }
            }

            using (RegistryKey? ide = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum\\IDE"))
            {
                if (ide != null)
                {
                    foreach (string controller in ide.GetSubKeyNames())
                    {
                        using RegistryKey? controllerKey = ide.OpenSubKey(controller);
                        if (controllerKey == null) continue;
                        foreach (string disk in controllerKey.GetSubKeyNames())
                            AddSnapshotValues(snapshot, RegistryHive.LocalMachine,
                                $"SYSTEM\\CurrentControlSet\\Enum\\IDE\\{controller}\\{disk}", "SerialNumber");
                    }
                }
            }

            AddSnapshotValues(snapshot, RegistryHive.CurrentUser,
                "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\RunMRU",
                "MRU0", "MRU1", "MRU2", "MRU3", "MRU4");

            return snapshot;
        }

        private void CreateRestoreSnapshot(bool overwrite)
        {
            string folder = Path.GetDirectoryName(SnapshotPath)!;
            Directory.CreateDirectory(folder);
            if (!overwrite && File.Exists(SnapshotPath))
                return;

            string tempPath = SnapshotPath + ".tmp";
            try
            {
                RegistrySnapshot snapshot = BuildSnapshot();
                File.WriteAllText(tempPath, JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tempPath, SnapshotPath, true);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
        }

        private void RestoreSnapshot()
        {
            if (!File.Exists(SnapshotPath))
                throw new FileNotFoundException("Restore snapshot was not found.", SnapshotPath);

            RegistrySnapshot? snapshot = JsonSerializer.Deserialize<RegistrySnapshot>(File.ReadAllText(SnapshotPath));
            if (snapshot == null || snapshot.Version != 1 || snapshot.Entries == null)
                throw new InvalidDataException("Unsupported or damaged restore snapshot.");

            foreach (RegistrySnapshotEntry? entry in snapshot.Entries)
            {
                if (!IsAllowedSnapshotEntry(entry))
                    throw new InvalidDataException(
                        $"Snapshot contains an unexpected entry: {entry?.Hive}\\{entry?.Path} [{entry?.ValueName}]");

                RegistrySnapshotEntry validEntry = entry!;
                if (!validEntry.Exists)
                    continue;

                if (!IsSupportedSnapshotKind(validEntry.Kind))
                    throw new InvalidDataException(
                        $"Snapshot contains an unsupported value type for {validEntry.Hive}\\{validEntry.Path} [{validEntry.ValueName}]");

                if (validEntry.Data == null)
                    throw new InvalidDataException(
                        $"Snapshot is missing saved data for {validEntry.Hive}\\{validEntry.Path} [{validEntry.ValueName}]");

                try
                {
                    _ = DeserializeRegistryValue(validEntry);
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException(
                        $"Snapshot contains an invalid value for {validEntry.Hive}\\{validEntry.Path} [{validEntry.ValueName}]: {ex.Message}", ex);
                }
            }

            List<string> errors = new();
            foreach (RegistrySnapshotEntry entry in snapshot.Entries)
            {
                try
                {
                    RegistryKey root = entry.Hive.ToUpperInvariant() switch
                    {
                        "HKCU" => Registry.CurrentUser,
                        "HKLM" => Registry.LocalMachine,
                        _ => throw new InvalidDataException("Unknown registry hive.")
                    };
                    using RegistryKey? key = root.OpenSubKey(entry.Path, writable: true);
                    if (key == null)
                    {
                        if (entry.Exists)
                            throw new IOException("Registry key is missing.");
                        continue;
                    }
                    if (!entry.Exists)
                    {
                        key.DeleteValue(entry.ValueName, false);
                        continue;
                    }

                    key.SetValue(entry.ValueName, DeserializeRegistryValue(entry) ??
                        throw new InvalidDataException("Missing saved value."), entry.Kind);
                }
                catch (Exception ex)
                {
                    errors.Add($"{entry.Hive}\\{entry.Path} [{entry.ValueName}]: {ex.Message}");
                }
            }
            if (errors.Count > 0)
                throw new IOException($"Restore incomplete ({errors.Count} errors). Snapshot retained.\n" +
                    string.Join("\n", errors.Take(5)));
        }

        private void AppendLogEntryToWindow(string logEntryBefore, string logEntryAfter)
        {
            if (logWindow == null || logWindow.IsDisposed)
                return;

            void AddEntry()
            {
                if (logWindow != null && !logWindow.IsDisposed)
                    logWindow.AddLogEntry(logEntryBefore, logEntryAfter);
            }

            logs window = logWindow;
            if (window.InvokeRequired)
            {
                try
                {
                    window.BeginInvoke((Action)AddEntry);
                }
                catch (InvalidOperationException)
                {
                }
            }
            else
            {
                AddEntry();
            }
        }

        public static bool LocalAreaConection(string adapterId, bool enable = true)
        {
            string? interfaceName = null;
            foreach (NetworkInterface i in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (string.Equals(i.Id, adapterId, StringComparison.OrdinalIgnoreCase))
                {
                    interfaceName = i.Name;
                    break;
                }
            }

            if (interfaceName == null)
            {
                Debug.WriteLine($"Network adapter not found: {adapterId}");
                return false;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("interface");
                psi.ArgumentList.Add("set");
                psi.ArgumentList.Add("interface");
                psi.ArgumentList.Add(interfaceName);
                psi.ArgumentList.Add(enable ? "enable" : "disable");

                using Process? process = Process.Start(psi);
                if (process == null)
                    return false;

                process.WaitForExit();
                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to change adapter state: {ex.Message}");
                return false;
            }
        }


        public static string RandomId(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            if (length <= 0)
                return string.Empty;

            char[] result = new char[length];
            for (int i = 0; i < length; i++)
                result[i] = chars[Random.Shared.Next(chars.Length)];

            return new string(result);
        }


        private static string RandomIdprid(int length)
        {
            const string digits = "0123456789";
            const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            if (length <= 0)
                return string.Empty;

            char[] id = new char[length];
            int dashIndex = 5;
            int letterIndex = 18;
            for (int i = 0; i < length; i++)
            {
                if (i == dashIndex)
                {
                    id[i] = '-';
                    dashIndex += 6;
                }
                else if (i == letterIndex || i == letterIndex + 1)
                {
                    id[i] = letters[Random.Shared.Next(letters.Length)];
                }
                else
                {
                    id[i] = digits[Random.Shared.Next(digits.Length)];
                }
            }
            return new string(id);
        }


        private static string RandomIdprid2()
        {
            const string digits = "0123456789";
            const string letters = "abcdef";
            char[] id = new char[36];

            for (int i = 0; i < id.Length; i++)
            {
                if (i == 8 || i == 13 || i == 18 || i == 23)
                {
                    id[i] = '-';
                }
                else if (i % 5 == 4)
                {
                    id[i] = letters[Random.Shared.Next(letters.Length)];
                }
                else
                {
                    id[i] = digits[Random.Shared.Next(digits.Length)];
                }
            }

            return new string(id);
        }


        public static string RandomMac()
        {
            const string chars = "ABCDEF0123456789";
            const string windows = "26AE";
            char[] result = new char[17];
            result[2] = '-';
            result[5] = '-';
            result[8] = '-';
            result[11] = '-';
            result[14] = '-';

            int[] positions = { 0, 1, 3, 4, 6, 7, 9, 10, 12, 13, 15, 16 };
            for (int i = 0; i < positions.Length; i++)
            {
                if (i == 1)
                    result[positions[i]] = windows[Random.Shared.Next(windows.Length)];
                else
                    result[positions[i]] = chars[Random.Shared.Next(chars.Length)];
            }

            return new string(result);
        }


        private static readonly string[] RequiredRegistryEntries =
        {
            "HARDWARE\\DEVICEMAP\\Scsi",
            "HARDWARE\\DESCRIPTION\\System\\MultifunctionAdapter\\0\\DiskController\\0\\DiskPeripheral",
            "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName",
            "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName",
            "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters",
            "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces",
            "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001",
            "SOFTWARE\\Microsoft\\Cryptography",
            "SOFTWARE\\Microsoft\\SQMClient",
            "SYSTEM\\CurrentControlSet\\Control\\SystemInformation",
            "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate",
            "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}",
            "SYSTEM\\CurrentControlSet\\Control\\Nsi\\{eb004a03-9b1a-11d4-9123-0050047759bc}\\26",
            "HARDWARE\\DESCRIPTION\\System\\BIOS"
        };

        private static bool HasRequiredRegistryEntries(out List<string> missingEntries)
        {
            missingEntries = new List<string>();
            foreach (string entry in RequiredRegistryEntries)
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(entry);
                if (key == null)
                    missingEntries.Add(entry);
            }
            return missingEntries.Count == 0;
        }

        private async void spoofall_Click(object sender, EventArgs e)
        {
            if (!HasRequiredRegistryEntries(out List<string> missingEntries))
            {
                ShowNotification(
                    "Error: One or more required registry entries are missing:" + Environment.NewLine +
                    string.Join(Environment.NewLine, missingEntries),
                    NotificationType.Error);
                return;
            }

            try
            {
                CreateRestoreSnapshot(overwrite: false);
            }
            catch (Exception ex)
            {
                ShowNotification("Could not create the restore snapshot: " + ex.Message, NotificationType.Error);
                return;
            }

            bool allOk = await DiskAsync();
            allOk &= SpoofMac();
            allOk &= SpoofHwProfile();
            allOk &= SpoofMachineGuid();
            allOk &= SpoofPcName();
            allOk &= SpoofDisplay();
            allOk &= SpoofEfi();
            allOk &= SpoofSmbios();
            allOk &= SpoofProductId();
            allOk &= SpoofBiosReleaseDate();
            allOk &= SpoofMachineId();

            if (allOk)
                ShowNotification("All functions executed successfully.", NotificationType.Success);
            else
                ShowNotification("Finished with errors. Check the previous messages.", NotificationType.Warning);
        }


        private static readonly string[] diskNames =
        {
            "Samsung SSD 870 QVO 1TB",
            "NVMe KINGSTON SA2000M2105",
            "Crucial MX500 1TB",
            "WD Blue 2TB",
            "Seagate Barracuda 4TB",
            "Intel 660p 1TB",
            "SanDisk Ultra 3D 2TB",
            "Toshiba X300 6TB",
            "Adata XPG SX8200 Pro 1TB",
            "HP EX920 512GB",
            "Kingston A2000 500GB",
            "Corsair MP600 2TB",
            "Western Digital Black 6TB",
            "Crucial P1 1TB",
            "Seagate FireCuda 2TB",
            "Samsung 970 EVO Plus 1TB",
            "ADATA Swordfish 500GB",
            "Toshiba N300 8TB",
            "WD Red Pro 10TB",
            "Kingston KC600 256GB",
        };

        private async void disk_Click(object sender, EventArgs e)
        {
            await DiskAsync();
        }

        private async Task<bool> DiskAsync()
        {
            await Task.Yield();
            try
            {
                using (RegistryKey? scsiPorts = Registry.LocalMachine.OpenSubKey("HARDWARE\\DEVICEMAP\\Scsi"))
                {
                    if (scsiPorts == null)
                    {
                        ShowNotification("ScsiPorts key not found.", NotificationType.Error);
                        return false;
                    }

                    foreach (string port in scsiPorts.GetSubKeyNames())
                    {
                        using RegistryKey? scsiBuses = Registry.LocalMachine.OpenSubKey($"HARDWARE\\DEVICEMAP\\Scsi\\{port}");
                        if (scsiBuses == null)
                        {
                            ShowNotification("ScsiBuses key not found.", NotificationType.Error);
                            return false;
                        }

                        foreach (string bus in scsiBuses.GetSubKeyNames())
                        {
                            using RegistryKey? scsiBus = Registry.LocalMachine.OpenSubKey(
                                $"HARDWARE\\DEVICEMAP\\Scsi\\{port}\\{bus}\\Target Id 0\\Logical Unit Id 0", true);
                            if (scsiBus == null)
                                continue;

                            object? deviceTypeValue = scsiBus.GetValue("DeviceType");
                            if (deviceTypeValue == null ||
                                !string.Equals(deviceTypeValue.ToString(), "DiskPeripheral", StringComparison.OrdinalIgnoreCase))
                                continue;

                            string identifierBefore = scsiBus.GetValue("Identifier")?.ToString() ?? string.Empty;
                            string serialNumberBefore = scsiBus.GetValue("SerialNumber")?.ToString() ?? string.Empty;

                            string identifierAfter = GetRandomDiskName();
                            string serialNumberAfter = RandomId(14);
                            string logBefore = $"DiskPeripheral {bus}\\Target Id 0\\Logical Unit Id 0 - Identifier: {identifierBefore}, SerialNumber: {serialNumberBefore}";
                            string logAfter = $"DiskPeripheral {bus}\\Target Id 0\\Logical Unit Id 0 - Identifier: {identifierAfter}, SerialNumber: {serialNumberAfter}";
                            SaveLogs("disk", logBefore, logAfter);

                            scsiBus.SetValue("DeviceIdentifierPage", Encoding.UTF8.GetBytes(serialNumberAfter));
                            scsiBus.SetValue("Identifier", identifierAfter);
                            scsiBus.SetValue("InquiryData", Encoding.UTF8.GetBytes(identifierAfter));
                            scsiBus.SetValue("SerialNumber", serialNumberAfter);
                        }
                    }
                }

                using (RegistryKey? diskKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum\\IDE"))
                {
                    if (diskKey != null)
                    {
                        foreach (string controllerId in diskKey.GetSubKeyNames())
                        {
                            using RegistryKey? controller = diskKey.OpenSubKey(controllerId);
                            if (controller == null)
                                continue;

                            foreach (string diskId in controller.GetSubKeyNames())
                            {
                                using RegistryKey? disk = controller.OpenSubKey(diskId, true);
                                if (disk == null)
                                    continue;

                                string serialNumberBefore = disk.GetValue("SerialNumber")?.ToString() ?? string.Empty;
                                string serialNumberAfter = RandomId(14);
                                string logBefore = $"Hard Disk {diskId} - SerialNumber: {serialNumberBefore}";
                                string logAfter = $"Hard Disk {diskId} - SerialNumber: {serialNumberAfter}";
                                SaveLogs("disk", logBefore, logAfter);

                                disk.SetValue("SerialNumber", serialNumberAfter);
                            }
                        }
                    }
                }

                ShowNotification("DISK successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while spoofing the DISK: " + ex.Message, NotificationType.Error);
                return false;
            }
        }

        private static string GetRandomDiskName()
        {
            int index = Random.Shared.Next(diskNames.Length);
            return diskNames[index];
        }



        private void mac_Click(object sender, EventArgs e)
        {
            SpoofMac();
        }

        private bool SpoofMac()
        {
            try
            {
                bool failed = SpoofMAC();
                if (failed)
                {
                    ShowNotification("Failed to spoof the MAC address. Run as administrator.", NotificationType.Error);
                    return false;
                }

                ShowNotification("MAC address successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while spoofing the MAC address: " + ex.Message, NotificationType.Error);
                return false;
            }
        }

        private bool SpoofMAC()
        {
            bool err = false;
            bool processedAdapter = false;

            using RegistryKey? networkAdapters = Registry.LocalMachine.OpenSubKey(
                "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}");
            if (networkAdapters == null)
                return true;

            foreach (string adapter in networkAdapters.GetSubKeyNames())
            {
                if (adapter.Equals("Properties", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    using RegistryKey? networkAdapter = Registry.LocalMachine.OpenSubKey(
                        $"SYSTEM\\CurrentControlSet\\Control\\Class\\{{4d36e972-e325-11ce-bfc1-08002be10318}}\\{adapter}", true);
                    if (networkAdapter == null || networkAdapter.GetValue("BusType") == null)
                        continue;

                    string? adapterId = networkAdapter.GetValue("NetCfgInstanceId")?.ToString();
                    if (string.IsNullOrEmpty(adapterId))
                        continue;

                    processedAdapter = true;
                    string? macBefore = networkAdapter.GetValue("NetworkAddress")?.ToString();
                    string macAfter = RandomMac();
                    bool disableOk = LocalAreaConection(adapterId, false);
                    if (!disableOk)
                        err = true;

                    try
                    {
                        networkAdapter.SetValue("NetworkAddress", macAfter);
                        SaveLogs("mac",
                            $"MAC Address {adapterId} - Before: {macBefore}",
                            $"MAC Address {adapterId} - After: {macAfter}");
                    }
                    finally
                    {
                        if (!LocalAreaConection(adapterId, true) && disableOk)
                            err = true;
                    }
                }
                catch (SecurityException)
                {
                    err = true;
                    break;
                }
                catch (UnauthorizedAccessException)
                {
                    err = true;
                    break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error spoofing adapter '{adapter}': {ex.Message}");
                    err = true;
                }
            }

            return err || !processedAdapter;
        }

        private void GUID_Click(object sender, EventArgs e)
        {
            SpoofHwProfile();
        }

        private bool SpoofHwProfile()
        {
            try
            {
                using RegistryKey? hardwareGuid = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001", true);
                if (hardwareGuid == null)
                {
                    ShowNotification("HardwareGUID key not found.", NotificationType.Error);
                    return false;
                }

                string? logBeforeValue = hardwareGuid.GetValue("HwProfileGuid")?.ToString();
                string newValue = Guid.NewGuid().ToString();
                hardwareGuid.SetValue("HwProfileGuid", newValue);
                string logAfterValue = hardwareGuid.GetValue("HwProfileGuid")?.ToString() ?? newValue;

                SaveLogs("guid", "HwProfileGuid - Before: " + logBeforeValue, "HwProfileGuid - After: " + logAfterValue);
                ShowNotification("HwProfile successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred: " + ex.Message, NotificationType.Error);
                return false;
            }
        }


        private void MachineId_Click(object sender, EventArgs e)
        {
            SpoofMachineId();
        }

        private bool SpoofMachineId()
        {
            try
            {
                using RegistryKey? machineId = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\SQMClient", true);
                if (machineId == null)
                {
                    ShowNotification("MachineId key not found.", NotificationType.Error);
                    return false;
                }

                string? logBeforeValue = machineId.GetValue("MachineId")?.ToString();
                string newValue = Guid.NewGuid().ToString();
                machineId.SetValue("MachineId", newValue);
                string logAfterValue = machineId.GetValue("MachineId")?.ToString() ?? newValue;

                SaveLogs("guid", "MachineId - Before: " + logBeforeValue, "MachineId - After: " + logAfterValue);
                ShowNotification("MachineID successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred: " + ex.Message, NotificationType.Error);
                return false;
            }
        }


        private void BIOSReleaseDate_Click(object sender, EventArgs e)
        {
            SpoofBiosReleaseDate();
        }

        private bool SpoofBiosReleaseDate()
        {
            try
            {
                using RegistryKey? systemInfoKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\SystemInformation", true);
                if (systemInfoKey == null)
                {
                    ShowNotification("SystemInformation key not found.", NotificationType.Error);
                    return false;
                }

                int year = Random.Shared.Next(1990, 2023);
                int month = Random.Shared.Next(1, 13);
                int day = Random.Shared.Next(1, DateTime.DaysInMonth(year, month) + 1);
                string randomDate = new DateTime(year, month, day).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

                string? logBeforeValue = systemInfoKey.GetValue("BIOSReleaseDate")?.ToString();
                systemInfoKey.SetValue("BIOSReleaseDate", randomDate);
                string logAfterValue = systemInfoKey.GetValue("BIOSReleaseDate")?.ToString() ?? randomDate;
                SaveLogs("bios_release", "BIOSReleaseDate - Before: " + logBeforeValue, "BIOSReleaseDate - After: " + logAfterValue);
                ShowNotification("BiosRelease successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred: " + ex.Message, NotificationType.Error);
                return false;
            }
        }


        private void winid_Click(object sender, EventArgs e)
        {
            SpoofMachineGuid();
        }

        private bool SpoofMachineGuid()
        {
            try
            {
                using RegistryKey? machineGuidKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Cryptography", true);
                if (machineGuidKey == null)
                {
                    ShowNotification("Machine GUID registry key not found.", NotificationType.Error);
                    return false;
                }

                string? machineGuidBefore = machineGuidKey.GetValue("MachineGuid")?.ToString();
                string newMachineGuid = RandomIdprid2();
                machineGuidKey.SetValue("MachineGuid", newMachineGuid);

                SaveLogs("ChangeMachineGuid",
                    $"Machine GUID - Before: {machineGuidBefore}",
                    $"Machine GUID - After: {newMachineGuid}");
                ShowNotification("Machine GUID successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while changing the machine GUID: " + ex.Message, NotificationType.Error);
                return false;
            }
        }



        private void pcname_Click(object sender, EventArgs e)
        {
            SpoofPcName();
        }

        private bool SpoofPcName()
        {
            try
            {
                using RegistryKey? computerNameKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName", true);
                using RegistryKey? activeComputerNameKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName", true);
                using RegistryKey? hostnameKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", true);
                using RegistryKey? interfacesKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces", true);

                if (computerNameKey == null)
                {
                    ShowNotification("ComputerName key not found.", NotificationType.Error);
                    return false;
                }
                if (activeComputerNameKey == null)
                {
                    ShowNotification("ActiveComputerName key not found.", NotificationType.Error);
                    return false;
                }
                if (hostnameKey == null)
                {
                    ShowNotification("Hostname key not found.", NotificationType.Error);
                    return false;
                }

                string originalName = computerNameKey.GetValue("ComputerName")?.ToString() ?? string.Empty;
                string newName = "SecHex-" + RandomId(7);

                computerNameKey.SetValue("ComputerName", newName);
                computerNameKey.SetValue("ActiveComputerName", newName);
                computerNameKey.SetValue("ComputerNamePhysicalDnsDomain", "");

                activeComputerNameKey.SetValue("ComputerName", newName);
                activeComputerNameKey.SetValue("ActiveComputerName", newName);
                activeComputerNameKey.SetValue("ComputerNamePhysicalDnsDomain", "");

                hostnameKey.SetValue("Hostname", newName);
                hostnameKey.SetValue("NV Hostname", newName);

                if (interfacesKey != null)
                {
                    foreach (string interfaceName in interfacesKey.GetSubKeyNames())
                    {
                        using RegistryKey? interfaceKey = interfacesKey.OpenSubKey(interfaceName, true);
                        if (interfaceKey == null)
                            continue;

                        interfaceKey.SetValue("Hostname", newName);
                        interfaceKey.SetValue("NV Hostname", newName);
                    }
                }

                string logBefore = "ComputerName - Before: " + originalName;
                string logAfter = "ComputerName - After: " + newName;
                SaveLogs("pcname", logBefore, logAfter);
                ShowNotification("PC-Name successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while spoofing the PC name: " + ex.Message, NotificationType.Error);
                return false;
            }
        }


        private void display_Click(object sender, EventArgs e)
        {
            SpoofDisplay();
        }

        private bool SpoofDisplay()
        {
            try
            {
                using RegistryKey? displaySettings = Registry.CurrentUser.OpenSubKey(
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\RunMRU", true);
                if (displaySettings == null)
                {
                    ShowNotification("Display settings registry key not found.", NotificationType.Error);
                    return false;
                }

                string? originalDisplayId = displaySettings.GetValue("MRU0")?.ToString();
                int displayId = RandomDisplayId();
                string spoofedDisplayId = $"SpoofedDisplay{displayId}";

                displaySettings.SetValue("MRU0", spoofedDisplayId);
                displaySettings.SetValue("MRU1", spoofedDisplayId);
                displaySettings.SetValue("MRU2", spoofedDisplayId);
                displaySettings.SetValue("MRU3", spoofedDisplayId);
                displaySettings.SetValue("MRU4", spoofedDisplayId);

                SaveLogs("display", "Display ID - Before: " + originalDisplayId, "Display ID - After: " + spoofedDisplayId);
                ShowNotification("Display successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while changing the display ID: " + ex.Message, NotificationType.Error);
                return false;
            }
        }

        private static int RandomDisplayId()
        {
            return Random.Shared.Next(1, 9);
        }


        private void efi_Click(object sender, EventArgs e)
        {
            SpoofEfi();
        }

        private bool SpoofEfi()
        {
            try
            {
                using RegistryKey? efiVariables = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\Nsi\\{eb004a03-9b1a-11d4-9123-0050047759bc}\\26", true);
                if (efiVariables == null)
                {
                    ShowNotification("EFI variables registry key not found.", NotificationType.Error);
                    return false;
                }

                string? efiVariableIdBefore = efiVariables.GetValue("VariableId")?.ToString();
                string newEfiVariableId = Guid.NewGuid().ToString();
                efiVariables.SetValue("VariableId", newEfiVariableId);

                SaveLogs("efi",
                    "EFI Variable ID - Before: " + efiVariableIdBefore,
                    "EFI Variable ID - After: " + newEfiVariableId);
                ShowNotification("EFI successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while executing the EFI Function: " + ex.Message, NotificationType.Error);
                return false;
            }
        }


        private void siticoneButton1_Click(object sender, EventArgs e)
        {
            SpoofSmbios();
        }

        private bool SpoofSmbios()
        {
            try
            {
                using RegistryKey? smbiosData = Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\BIOS", true);
                if (smbiosData == null)
                {
                    ShowNotification("SMBIOS data registry key not found.", NotificationType.Error);
                    return false;
                }

                string? serialNumberBefore = smbiosData.GetValue("SystemSerialNumber")?.ToString();
                string newSerialNumber = RandomId(10);
                smbiosData.SetValue("SystemSerialNumber", newSerialNumber);

                SaveLogs("smbios",
                    "SMBIOS SystemSerialNumber - Before: " + serialNumberBefore,
                    "SMBIOS SystemSerialNumber - After: " + newSerialNumber);
                ShowNotification("SMBIOS successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while executing the SMBIOS Function: " + ex.Message, NotificationType.Error);
                return false;
            }
        }

        private void product_Click(object sender, EventArgs e)
        {
            SpoofProductId();
        }

        private bool SpoofProductId()
        {
            try
            {
                using RegistryKey? productKey = Registry.LocalMachine.OpenSubKey(
                    "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", true);
                if (productKey == null)
                {
                    ShowNotification("Product registry key not found.", NotificationType.Error);
                    return false;
                }

                string? originalProductId = productKey.GetValue("ProductId")?.ToString();
                string newProductId = RandomIdprid(23);
                productKey.SetValue("ProductId", newProductId);

                SaveLogs("product",
                    "Product ID - Before: " + originalProductId,
                    "Product ID - After: " + newProductId);
                ShowNotification("Product ID successfully spoofed.", NotificationType.Success);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while changing the Product ID: " + ex.Message, NotificationType.Error);
                return false;
            }
        }

        private void backup_Click(object sender, EventArgs e)
        {
            try
            {
                CreateRestoreSnapshot(overwrite: true);
                MessageBox.Show("Restore snapshot created successfully.", "Backup Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred while creating the restore snapshot: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void restore_Click(object sender, EventArgs e)
        {
            DialogResult confirmation = MessageBox.Show(
                "Restore all saved values from the last snapshot? The current spoofed values will be replaced.",
                "Confirm restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirmation != DialogResult.Yes)
                return;

            try
            {
                RestoreSnapshot();
                try
                {
                    File.Delete(SnapshotPath);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
                MessageBox.Show("System values restored successfully. A reboot may be required.",
                    "Restore Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred while restoring the snapshot: " + ex.Message,
                    "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void req_Click(object sender, EventArgs e)
        {
            if (!HasRequiredRegistryEntries(out List<string> missingEntries))
            {
                string errorMessage = "Registry entries not found:";
                foreach (string entry in missingEntries)
                    errorMessage += Environment.NewLine + entry;
                ShowNotification(errorMessage, NotificationType.Error);
            }
            else
            {
                ShowNotification("All registry entries exist.", NotificationType.Success);
            }
        }


        private async void ShowNotification(string message, NotificationType type)
        {
            await notificationLock.WaitAsync();
            try
            {
                if (IsDisposed)
                    return;

                SystemSounds.Exclamation.Play();

                string originalMessage = label1.Text;
                Color originalColor = label1.ForeColor;
                bool originalVisibility = label1.Visible;

                try
                {
                    label1.Text = message;

                    Color startColor = Color.Magenta;
                    Color targetColor = Color.FromArgb(255, 16, 16, 17);

                    await ChangeColor(label1, startColor, targetColor, 300);
                }
                finally
                {
                    if (!IsDisposed && !label1.IsDisposed)
                    {
                        label1.Text = originalMessage;
                        label1.ForeColor = originalColor;
                        label1.Visible = originalVisibility;
                    }
                }
            }
            finally
            {
                notificationLock.Release();
            }
        }

        private async Task ChangeColor(Label label, Color startColor, Color targetColor, int duration)
        {
            int steps = 70;
            int delay = duration / steps;

            for (int i = 0; i <= steps; i++)
            {
                int currentR = startColor.R + (int)Math.Round((double)i / steps * (targetColor.R - startColor.R));
                int currentG = startColor.G + (int)Math.Round((double)i / steps * (targetColor.G - startColor.G));
                int currentB = startColor.B + (int)Math.Round((double)i / steps * (targetColor.B - startColor.B));

                if (label.IsDisposed)
                    return;

                label.ForeColor = Color.FromArgb(255, currentR, currentG, currentB);
                await Task.Delay(delay);
            }
        }

        //temp 
        private MessageBoxIcon GetNotificationIcon(NotificationType type)
        {
            switch (type)
            {
                case NotificationType.Success:
                    return MessageBoxIcon.Information;
                case NotificationType.Error:
                    return MessageBoxIcon.Error;
                case NotificationType.Warning:
                    return MessageBoxIcon.Warning;
                default:
                    return MessageBoxIcon.None;
            }
        }

        private enum NotificationType
        {
            Success,
            Error,
            Warning
        }

        private void systemcleaner_CheckedChanged(object sender, EventArgs e)
        {
            isAfricaToggleOn = systemcleaner.Checked;
            if (isAfricaToggleOn)
            {
                OpenAfrica();
            }
            else
            {
                CloseAfrica();
            }
        }

        private void logwind_CheckedChanged(object sender, EventArgs e)
        {
            if (logwind.Checked)
                OpenLogWindow();
            else
                CloseLogWindow();
        }

        private void lgbt_CheckedChanged(object sender, EventArgs e)
        {
            MetroCheckBox checkBox = (MetroCheckBox)sender;

            if (checkBox.Checked)
            {
                AnimateButtonsBorderColor(disk, winid, efi, HwProfile, spoofall, mac, display, pcname, backup, product, req, sm, BIOSReleaseDate, MachineId);
            }
            else
            {
                StopButtonAnimation(disk, winid, efi, HwProfile, spoofall, mac, display, pcname, backup, product, req, sm, BIOSReleaseDate, MachineId);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}
