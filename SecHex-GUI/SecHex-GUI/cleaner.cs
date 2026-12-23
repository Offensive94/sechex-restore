using Microsoft.Win32;
using System.Diagnostics;
using System.ServiceProcess;

namespace SecHex_GUI
{

    public partial class south_africa : MetroFramework.Forms.MetroForm
    {
        public south_africa()
        {
            InitializeComponent();
            SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();
            this.DoubleBuffered = true;
        }

        private static (int ExitCode, string Output, string Error) RunProcess(string fileName, string arguments)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(fileName)
            {
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using Process process = new Process { StartInfo = startInfo };
            process.Start();

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            Task.WaitAll(outputTask, errorTask);

            return (process.ExitCode, outputTask.Result, errorTask.Result);
        }

        private static int RunCommand(string command, string arguments)
        {
            return RunProcess(command, arguments).ExitCode;
        }

        // Functions
        private void FlushDnsCache()
        {
            try
            {
                var result = RunProcess("ipconfig", "/flushdns");
                if (result.ExitCode == 0)
                    MessageBox.Show("DNS-Cache cleared.");
                else
                    MessageBox.Show("Error clearing DNS-Cache: " + result.Error.Trim());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }


        private void ClearWindowsLogs()
        {
            try
            {
                var listResult = RunProcess("wevtutil", "el");
                if (listResult.ExitCode != 0)
                {
                    MessageBox.Show("Error reading Windows Logs: " + listResult.Error.Trim());
                    return;
                }

                string[] logs = listResult.Output
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                int cleared = 0;
                int failed = 0;
                foreach (string logName in logs)
                {
                    var clearResult = RunProcess("wevtutil", $"cl \"{logName}\"");
                    if (clearResult.ExitCode == 0)
                        cleared++;
                    else
                        failed++;
                }

                if (failed == 0)
                    MessageBox.Show($"Windows Logs cleared ({cleared} log(s)).");
                else
                    MessageBox.Show($"Windows Logs cleared: {cleared}, failed: {failed}.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void ClearTemporaryCache()
        {
            ClearDirectoryContents(Path.GetTempPath(), true, "Temporary cache cleared.");
        }

        private void ClearWindowsTempLol()
        {
            string windowsTempPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
            ClearDirectoryContents(windowsTempPath, false, "Windows Temp folder cleared.");
        }

        private void ClearDirectoryContents(string folderPath, bool onlyOlderThanSevenDays, string successMessage)
        {
            try
            {
                DirectoryInfo tempDirectory = new DirectoryInfo(folderPath);
                if (!tempDirectory.Exists)
                {
                    MessageBox.Show("Folder not found: " + folderPath);
                    return;
                }

                DateTime thresholdDate = DateTime.Now.AddDays(-7);
                int skipped = 0;

                foreach (FileInfo file in tempDirectory.GetFiles())
                {
                    try
                    {
                        if (!onlyOlderThanSevenDays || file.LastWriteTime < thresholdDate)
                            file.Delete();
                    }
                    catch (Exception ex)
                    {
                        skipped++;
                        Debug.WriteLine($"Could not delete '{file.FullName}': {ex.Message}");
                    }
                }

                foreach (DirectoryInfo subDirectory in tempDirectory.GetDirectories())
                {
                    try
                    {
                        if (!onlyOlderThanSevenDays || subDirectory.LastWriteTime < thresholdDate)
                            subDirectory.Delete(true);
                    }
                    catch (Exception ex)
                    {
                        skipped++;
                        Debug.WriteLine($"Could not delete '{subDirectory.FullName}': {ex.Message}");
                    }
                }

                if (skipped == 0)
                    MessageBox.Show(successMessage);
                else
                    MessageBox.Show($"{successMessage} {skipped} item(s) skipped because they are in use.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void TcpRst()
        {
            try
            {
                var result = RunProcess("netsh", "int ip reset");
                if (result.ExitCode == 0)
                    MessageBox.Show("TCP/IP reset successful. A reboot may be required.");
                else
                    MessageBox.Show("Error resetting TCP/IP: " + result.Error.Trim());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void CookieRst()
        {
            try
            {
                string chromeCookiesPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Google", "Chrome", "User Data", "Default", "Cookies");

                if (File.Exists(chromeCookiesPath))
                {
                    File.Delete(chromeCookiesPath);
                    MessageBox.Show("Chrome cookies cleared.");
                }
                else
                {
                    MessageBox.Show("Chrome cookies not found.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void FirefoxCookieReset()
        {
            try
            {
                string firefoxProfilesPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Mozilla", "Firefox", "Profiles");

                if (!Directory.Exists(firefoxProfilesPath))
                {
                    MessageBox.Show("No Firefox profiles found.");
                    return;
                }

                string[] profileFolders = Directory.GetDirectories(firefoxProfilesPath);
                if (profileFolders.Length == 0)
                {
                    MessageBox.Show("No Firefox profiles found.");
                    return;
                }

                string? selectedProfileFolder = FindDefaultFirefoxProfile(firefoxProfilesPath);
                if (selectedProfileFolder == null || !Directory.Exists(selectedProfileFolder))
                {
                    selectedProfileFolder = profileFolders
                        .OrderByDescending(folder => Directory.GetLastWriteTimeUtc(folder))
                        .First();
                }

                string cookiesFilePath = Path.Combine(selectedProfileFolder, "cookies.sqlite");
                if (File.Exists(cookiesFilePath))
                {
                    File.Delete(cookiesFilePath);
                    MessageBox.Show("Firefox cookies cleared.");
                }
                else
                {
                    MessageBox.Show("Firefox cookies not found.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private static string? FindDefaultFirefoxProfile(string profilesPath)
        {
            string parentDirectory = Directory.GetParent(profilesPath)?.FullName ?? profilesPath;
            string iniPath = Path.Combine(parentDirectory, "profiles.ini");
            if (!File.Exists(iniPath))
                return null;

            string? currentPath = null;
            bool isDefault = false;
            bool isRelative = true;

            foreach (string rawLine in File.ReadAllLines(iniPath))
            {
                string line = rawLine.Trim();
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    if (isDefault && !string.IsNullOrEmpty(currentPath))
                        return Path.GetFullPath(Path.Combine(isRelative ? profilesPath : parentDirectory, currentPath));

                    currentPath = null;
                    isDefault = false;
                    isRelative = true;
                }
                else if (line.StartsWith("Path=", StringComparison.OrdinalIgnoreCase))
                {
                    currentPath = line.Substring("Path=".Length).Trim();
                }
                else if (line.StartsWith("Default=1", StringComparison.OrdinalIgnoreCase))
                {
                    isDefault = true;
                }
                else if (line.StartsWith("IsRelative=0", StringComparison.OrdinalIgnoreCase))
                {
                    isRelative = false;
                }
            }

            if (isDefault && !string.IsNullOrEmpty(currentPath))
                return Path.GetFullPath(Path.Combine(isRelative ? profilesPath : parentDirectory, currentPath));

            return null;
        }

        // THANKS TO Starcharms -> github.com/starcharms
        private async Task rstreset()
        {
            List<int> disabledAdapters = new List<int>();
            try
            {
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\BFE\" /v \"Start\" /t REG_DWORD /d \"2\" /f");
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\Dnscache\" /v \"Start\" /t REG_DWORD /d \"2\" /f");
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\MpsSvc\" /v \"Start\" /t REG_DWORD /d \"2\" /f");
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\WinHttpAutoProxySvc\" /v \"Start\" /t REG_DWORD /d \"3\" /f");
                RunCommand("sc", "config Dhcp start= auto");
                RunCommand("sc", "config DPS start= auto");
                RunCommand("sc", "config lmhosts start= auto");
                RunCommand("sc", "config NlaSvc start= auto");
                RunCommand("sc", "config nsi start= auto");
                RunCommand("sc", "config RmSvc start= auto");
                RunCommand("sc", "config Wcmsvc start= auto");
                RunCommand("sc", "config WdiServiceHost start= demand");
                RunCommand("sc", "config Winmgmt start= auto");
                RunCommand("sc", "config NcbService start= demand");
                RunCommand("sc", "config Netman start= demand");
                RunCommand("sc", "config netprofm start= demand");
                RunCommand("sc", "config WlanSvc start= auto");
                RunCommand("sc", "config WwanSvc start= demand");
                RunCommand("net", "start Dhcp");
                RunCommand("net", "start DPS");
                RunCommand("net", "start NlaSvc");
                RunCommand("net", "start nsi");
                RunCommand("net", "start RmSvc");
                RunCommand("net", "start Wcmsvc");

                for (int index = 0; index < 6; index++)
                {
                    disabledAdapters.Add(index);
                    DisableNetworkAdapter(index);
                }

                await Task.Delay(6000);

                foreach (int index in disabledAdapters)
                    EnableNetworkAdapter(index);
                disabledAdapters.Clear();

                RunCommand("arp", "-d *");
                RunCommand("route", "-f");
                RunCommand("nbtstat", "-R");
                RunCommand("nbtstat", "-RR");
                RunCommand("netsh", "advfirewall reset");
                RunCommand("netcfg", "-d");
                RunCommand("netsh", "winsock reset");
                RunCommand("netsh", "int 6to4 reset all");
                RunCommand("netsh", "int httpstunnel reset all");
                RunCommand("netsh", "int ip reset");
                RunCommand("netsh", "int isatap reset all");
                RunCommand("netsh", "int portproxy reset all");
                RunCommand("netsh", "int tcp reset all");
                RunCommand("netsh", "int teredo reset all");
                RunCommand("ipconfig", "/release");
                RunCommand("ipconfig", "/flushdns");
                RunCommand("ipconfig", "/renew");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during connection reset: " + ex.Message);
            }
            finally
            {
                foreach (int index in disabledAdapters)
                    EnableNetworkAdapter(index);
            }
        }

        // THANKS TO Starcharms -> github.com/starcharms

        private void Fortnite()
        {
            try
            {
                KillProcesses(new[]
                {
                    "epicgameslauncher.exe",
                    "FortniteClient-Win64-Shipping_EAC.exe",
                    "FortniteClient-Win64-Shipping.exe",
                    "FortniteClient-Win64-Shipping_BE.exe",
                    "FortniteLauncher.exe",
                    "EasyAntiCheat_Setup.exe",
                    "EasyAntiCheat.exe",
                    "EpicWebHelper.exe",
                    "BEService_x64.exe",
                    "dnf.exe",
                    "BattleEye.exe",
                    "BEService.exe",
                    "BEServices.exe"
                });
                StopService("BEService");
                StopService("EasyAntiCheat");

                MessageBox.Show("Fortnite ANTI Cheat successfully terminated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        // THANKS TO Starcharms -> github.com/starcharms

        private void FiveM()
        {
            try
            {
                KillProcesses(new[]
                {
                    "FiveM.exe",
                    "FiveM_b2802_DumpServer.exe",
                    "FiveM_b2802_GTAProcess.exe",
                    "FiveM_ChromeBrowser.exe",
                    "FiveM_ROSLauncher.exe",
                    "FiveM_FiveM_ROSService.exe",
                    "Steam.exe",
                    "EpicGamesLauncher.exe",
                    "EpicWebHelper.exe",
                    "smartscreen.exe",
                    "dnf.exe",
                    "CrossProxy.exe",
                    "tensafe_1.exe",
                    "tensafe_2.exe",
                    "tencentdl.exe",
                    "TenioDL.exe",
                    "uishell.exe",
                    "BackgroundDownloader.exe",
                    "conime.exe",
                    "QQDL.EXE",
                    "qqlogin.exe",
                    "dnfchina.exe",
                    "dnfchinatest.exe",
                    "txplatform.exe",
                    "Launcher.exe",
                    "LauncherPatcher.exe",
                    "SocialClubHelper.exe",
                    "RockstarErrorHandler.exe",
                    "RockstarService.exe"
                });
                StopService("Steam");
                StopService("Rockstar Games");
                StopService("FiveM");

                MessageBox.Show("FiveM ANTI Cheat successfully terminated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void Valoranto()
        {
            try
            {
                KillProcesses(new[]
                {
                    "EasyAntiCheat_Setup.exe",
                    "EasyAntiCheat.exe",
                    "BEService_x64.exe",
                    "smartscreen.exe",
                    "dnf.exe",
                    "CrossProxy.exe",
                    "tensafe_1.exe",
                    "tensafe_2.exe",
                    "tencentdl.exe",
                    "TenioDL.exe",
                    "uishell.exe",
                    "BackgroundDownloader.exe",
                    "conime.exe",
                    "QQDL.EXE",
                    "qqlogin.exe",
                    "dnfchina.exe",
                    "dnfchinatest.exe",
                    "txplatform.exe",
                    "Launcher.exe",
                    "LauncherPatcher.exe",
                    "OriginWebHelperService.exe",
                    "Origin.exe",
                    "OriginClientService.exe",
                    "OriginER.exe",
                    "OriginThinSetupInternal.exe",
                    "OriginLegacyCLI.exe",
                    "Agent.exe",
                    "Client.exe",
                    "BattleEye.exe",
                    "BEService.exe",
                    "BEServices.exe"
                });
                StopService("BEService");
                StopService("EasyAntiCheat");
                StopService("PunkBuster");
                StopService("Vanguard");
                StopService("ricocheat");

                MessageBox.Show("Valorant ANTI Cheat successfully terminated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }


        // THANKS TO Starcharms -> github.com/starcharms

        private int directoriesDeleted = 0;
        private int deleteFailures = 0;

        private void CleanAnticheatTraces()
        {
            try
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string commonAppData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

                string[] directories =
                {
                    Path.Combine(userProfile, "Documents", "Call of Duty Modern Warfare"),
                    Path.Combine(userProfile, "Documents", "Call of Duty Black Ops Cold War"),
                    Path.Combine(localAppData, "Battle.net"),
                    Path.Combine(localAppData, "Blizzard Entertainment"),
                    Path.Combine(appData, "Battle.net"),
                    Path.Combine(commonAppData, "Battle.net"),
                    Path.Combine(commonAppData, "Blizzard Entertainment"),
                    Path.Combine(programFiles, "Battle.net"),
                    Path.Combine(programFilesX86, "Blizzard Entertainment")
                };

                string[] registryKeys =
                {
                    @"SOFTWARE\WOW6432Node\EasyAntiCheat",
                    @"SYSTEM\ControlSet001\Services\EasyAntiCheat"
                };

                directoriesDeleted = 0;
                deleteFailures = 0;

                foreach (string directory in directories.Distinct(StringComparer.OrdinalIgnoreCase))
                    DeleteDirectory(directory);

                foreach (string registryKey in registryKeys)
                {
                    try
                    {
                        DeleteRegistryKey(registryKey);
                    }
                    catch (Exception ex)
                    {
                        deleteFailures++;
                        Debug.WriteLine($"Error deleting registry key '{registryKey}': {ex.Message}");
                    }
                }

                string message = $"Anti-Cheat trace cleanup finished. ({directoriesDeleted} item(s) removed";
                if (deleteFailures > 0)
                    message += $", {deleteFailures} failed";
                message += ")";
                MessageBox.Show(message, "Spoofy [Open Source]", MessageBoxButtons.OK,
                    deleteFailures > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cleaning Anti-Cheat traces: " + ex.Message);
            }
        }

        // THANKS TO Starcharms -> github.com/starcharms
        private void UnlinkXbox()
        {
            try
            {
                ShellTankstelle("Get-AppxPackage -AllUsers xbox | Remove-AppxPackage");
                StopAndDeleteService("XblAuthManager");
                StopAndDeleteService("XblGameSave");
                StopAndDeleteService("XboxNetApiSvc");
                StopAndDeleteService("XboxGipSvc");
                DeleteRegistryKey(@"HKLM\SYSTEM\CurrentControlSet\Services\xbgm");
                ScheduledTask("Microsoft\\XblGameSave\\XblGameSaveTask");
                ScheduledTask("Microsoft\\XblGameSave\\XblGameSaveTaskLogon");
                ModifyHosts("xboxlive.com", "127.0.0.1");
                ModifyHosts("user.auth.xboxlive.com", "127.0.0.1");
                ModifyHosts("presence-heartbeat.xboxlive.com", "127.0.0.1");

                MessageBox.Show("Xbox successfully terminated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void UnlinkDiscord()
        {
            try
            {
                string discordRoot = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Discord");
                string? modulePath = Directory.Exists(discordRoot)
                    ? Directory.GetDirectories(discordRoot, "app-*")
                        .Select(appDirectory => Path.Combine(appDirectory, "modules", "discord_rpc-1"))
                        .Where(Directory.Exists)
                        .OrderByDescending(path => Directory.GetLastWriteTimeUtc(path))
                        .FirstOrDefault()
                    : null;

                if (modulePath == null)
                {
                    ShowNotification("Discord RPC module not found.", NotificationType.Error);
                    return;
                }

                if (!RenameDir(modulePath, "SecHex_Was_Here"))
                    return;

                MessageBox.Show("Discord successfully terminated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        // THANKS TO Starcharms -> github.com/starcharms

        private bool RenameDir(string sourcePath, string newName)
        {
            try
            {
                if (!Directory.Exists(sourcePath))
                {
                    ShowNotification("Discord RPC module not found.", NotificationType.Error);
                    return false;
                }

                string parentDirectory = Path.GetDirectoryName(sourcePath) ?? string.Empty;
                string destination = Path.Combine(parentDirectory, newName);
                if (Directory.Exists(destination))
                    Directory.Delete(destination, true);

                Directory.Move(sourcePath, destination);
                return true;
            }
            catch (Exception ex)
            {
                ShowNotification("An error occurred while unlinking discord: " + ex.Message, NotificationType.Error);
                return false;
            }
        }

        private static void ScheduledTask(string taskName)
        {
            RunCommand("schtasks", $"/Change /TN \"{taskName}\" /disable");
        }

        private static void StopAndDeleteService(string serviceName)
        {
            RunCommand("sc", $"stop \"{serviceName}\"");
            RunCommand("sc", $"delete \"{serviceName}\"");
        }

        private static void ModifyHosts(string domain, string ipAddress)
        {
            string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");
            string lineToAdd = $"{ipAddress} {domain}";

            string[] lines = File.Exists(hostsPath) ? File.ReadAllLines(hostsPath) : Array.Empty<string>();
            foreach (string line in lines)
            {
                string content = line;
                int commentIndex = content.IndexOf('#');
                if (commentIndex >= 0)
                    content = content.Substring(0, commentIndex);

                string[] parts = content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 &&
                    parts.Skip(1).Any(existingDomain => existingDomain.Equals(domain, StringComparison.OrdinalIgnoreCase)))
                    return;
            }

            string prefix = string.Empty;
            if (File.Exists(hostsPath))
            {
                string contents = File.ReadAllText(hostsPath);
                if (contents.Length > 0 && !contents.EndsWith("\n", StringComparison.Ordinal))
                    prefix = Environment.NewLine;
            }

            File.AppendAllText(hostsPath, prefix + lineToAdd + Environment.NewLine);
        }

        private static void ShellTankstelle(string command)
        {
            var result = RunProcess(
                "powershell.exe",
                $"-ExecutionPolicy Bypass -NoProfile -Command \"{command}\"");

            if (!string.IsNullOrWhiteSpace(result.Error))
                throw new Exception("PowerShell Error: " + result.Error);

            if (result.ExitCode != 0)
                throw new Exception("PowerShell failed with exit code " + result.ExitCode);
        }

        private static void DisableNetworkAdapter(int index)
        {
            RunCommand("wmic", $"path win32_networkadapter where index={index} call disable");
        }

        private static void EnableNetworkAdapter(int index)
        {
            RunCommand("wmic", $"path win32_networkadapter where index={index} call enable");
        }

        private static void KillProcesses(IEnumerable<string> processNames)
        {
            foreach (string processName in processNames.Distinct(StringComparer.OrdinalIgnoreCase))
                KillProcess(processName);
        }

        // Kill a specific Windows task
        private static void KillProcess(string processName)
        {
            string name = processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? processName.Substring(0, processName.Length - 4)
                : processName;

            foreach (Process process in Process.GetProcessesByName(name))
            {
                try
                {
                    process.Kill();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Could not kill process '{processName}': {ex.Message}");
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private static void StopService(string serviceName)
        {
            try
            {
                using ServiceController service = new ServiceController(serviceName);
                if (service.Status == ServiceControllerStatus.Running)
                {
                    service.Stop();
                    service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
            catch (System.TimeoutException)
            {
            }
        }

        private void DeleteDirectory(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    directoriesDeleted++;
                    return;
                }

                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                    directoriesDeleted++;
                }
            }
            catch (Exception ex)
            {
                deleteFailures++;
                Debug.WriteLine($"Error deleting '{path}': {ex.Message}");
            }
        }

        private void DeleteRegistryKey(string keyPath)
        {
            string normalizedPath = keyPath.StartsWith("HKLM\\", StringComparison.OrdinalIgnoreCase)
                ? keyPath.Substring("HKLM\\".Length)
                : keyPath;
            Registry.LocalMachine.DeleteSubKeyTree(normalizedPath, false);
        }

        private void ShowNotification(string message, NotificationType type)
        {
            MessageBox.Show(message, "Spoofy [Open Source]", MessageBoxButtons.OK, GetNotificationIcon(type));
        }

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


        // Cleaning Functions
        private bool isTempClearCheckboxChecked = false;
        private bool isWinLogCheckboxChecked = false;
        private bool isDnsCheckboxChecked = false;
        private bool isWinTempCheckboxChecked = false;
        private bool isTcpCheckboxChecked = false;
        private bool isCookieCheckboxChecked = false;
        private bool isrstconnectCheckBoxChecked = false;
        private bool isFirefoxCookieResetChecked = false;


        // Anti Cheat Terminator
        private bool isfortniteChecked = false;
        private bool isfivemChecked = false;
        private bool isValorantChecked = false;
        private bool isAntiCheatTracerChecked = false;


        // Unlink Functions
        private bool isXboxChecked = false;
        private bool isDiscordChecked = false;

        private void dnsflush_CheckedChanged(object sender, EventArgs e)
        {
            isDnsCheckboxChecked = dnsflush.Checked;
        }

        private void tcpp_CheckedChanged(object sender, EventArgs e)
        {
            isTcpCheckboxChecked = tcpp.Checked;
        }

        private void wifireset_CheckedChanged(object sender, EventArgs e)
        {
            isrstconnectCheckBoxChecked = wifireset.Checked;
        }

        private void windowslogs_CheckedChanged(object sender, EventArgs e)
        {
            isWinLogCheckboxChecked = windowslogs.Checked;
        }

        private void tempfi_CheckedChanged(object sender, EventArgs e)
        {
            isTempClearCheckboxChecked = tempfi.Checked;
        }

        private void wintempp_CheckedChanged(object sender, EventArgs e)
        {
            isWinTempCheckboxChecked = wintempp.Checked;
        }

        private void chromecookies_CheckedChanged(object sender, EventArgs e)
        {
            isCookieCheckboxChecked = chromecookies.Checked;
        }

        private void firefoxcookies_CheckedChanged(object sender, EventArgs e)
        {
            isFirefoxCookieResetChecked = firefoxcookies.Checked;
        }


        // Anti Cheat Terminator

        private void fortnite_CheckedChanged(object sender, EventArgs e)
        {
            isfortniteChecked = fortnite.Checked;
        }

        private void fivemm_CheckedChanged(object sender, EventArgs e)
        {
            isfivemChecked = fivemm.Checked;
        }

        private void valorant_CheckedChanged(object sender, EventArgs e)
        {
            isValorantChecked = valorant.Checked;
        }

        private void antishittracer_CheckedChanged(object sender, EventArgs e)
        {
            isAntiCheatTracerChecked = antishittracer.Checked;
        }



        // Unlink Functions

        private void unlinkxbox_CheckedChanged(object sender, EventArgs e)
        {
            isXboxChecked = unlinkxbox.Checked;
        }

        private void unlinkdc_CheckedChanged(object sender, EventArgs e)
        {
            isDiscordChecked = unlinkdc.Checked;
        }


        private async void spoofall_Click(object sender, EventArgs e)
        {
            bool anySelected =
                isDnsCheckboxChecked || isWinLogCheckboxChecked || isTempClearCheckboxChecked ||
                isWinTempCheckboxChecked || isTcpCheckboxChecked || isCookieCheckboxChecked ||
                isFirefoxCookieResetChecked || isrstconnectCheckBoxChecked || isfortniteChecked ||
                isfivemChecked || isValorantChecked || isAntiCheatTracerChecked || isXboxChecked ||
                isDiscordChecked;

            if (!anySelected)
            {
                MessageBox.Show("Select at least one option.");
                return;
            }

            DialogResult confirmation = MessageBox.Show(
                "Selected actions can delete files and change system and network settings. Continue?",
                "Confirm cleaning",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmation != DialogResult.Yes)
                return;

            if (isDnsCheckboxChecked)
                FlushDnsCache();

            if (isWinLogCheckboxChecked)
                ClearWindowsLogs();

            if (isTempClearCheckboxChecked)
                ClearTemporaryCache();

            if (isWinTempCheckboxChecked)
                ClearWindowsTempLol();

            if (isTcpCheckboxChecked)
                TcpRst();

            if (isCookieCheckboxChecked)
                CookieRst();

            if (isFirefoxCookieResetChecked)
                FirefoxCookieReset();

            if (isrstconnectCheckBoxChecked)
                await rstreset();

            if (isfortniteChecked)
                Fortnite();

            if (isfivemChecked)
                FiveM();

            if (isValorantChecked)
                Valoranto();

            if (isAntiCheatTracerChecked)
                CleanAnticheatTraces();

            if (isXboxChecked)
                UnlinkXbox();

            if (isDiscordChecked)
                UnlinkDiscord();
        }

        private void south_africa_Load(object sender, EventArgs e)
        {

        }

    }
}
