using Microsoft.Win32;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Security;
using System.Text;

namespace HWID_Changer
{
    class Program
    {
        private const string ComputerNameKey = @"SYSTEM\CurrentControlSet\Control\ComputerName\ComputerName";
        private const string ActiveComputerNameKey = @"SYSTEM\CurrentControlSet\Control\ComputerName\ActiveComputerName";
        private const string TcpipParametersKey = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
        private const string TcpipInterfacesKey = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
        private const string ScsiBasePath = @"HARDWARE\DEVICEMAP\Scsi";
        private const string DiskPeripheralBasePath = @"HARDWARE\DESCRIPTION\System\MultifunctionAdapter\0\DiskController\0\DiskPeripheral";
        private const string SystemInformationKey = @"SYSTEM\CurrentControlSet\Control\SystemInformation";
        private const string NetworkClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
        private const string GpuKeyName = @"SYSTEM\CurrentControlSet\Enum\PCI\VEN_10DE&DEV_0DE1&SUBSYS_37621462&REV_A1";

        public static void CheckRegistryKeys()
        {
            try
            {
                CheckRegistryKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "InstallationID");
                CheckRegistryKey(ComputerNameKey, "ComputerName");
                CheckRegistryKey(ComputerNameKey, "ActiveComputerName");
                CheckRegistryKey(ComputerNameKey, "ComputerNamePhysicalDnsDomain");
                CheckRegistryKey(ActiveComputerNameKey, "ComputerName");
                CheckRegistryKey(ActiveComputerNameKey, "ActiveComputerName");
                CheckRegistryKey(ActiveComputerNameKey, "ComputerNamePhysicalDnsDomain");
                CheckRegistryKey(TcpipParametersKey, "Hostname");
                CheckRegistryKey(TcpipParametersKey, "NV Hostname");

                using (RegistryKey? interfaces = Registry.LocalMachine.OpenSubKey(TcpipInterfacesKey))
                {
                    if (interfaces == null)
                    {
                        Console.WriteLine("Registry-Key not found: " + TcpipInterfacesKey);
                    }
                    else
                    {
                        string[] interfaceNames = interfaces.GetSubKeyNames();
                        if (interfaceNames.Length == 0)
                            Console.WriteLine("Registry-Key not found: " + TcpipInterfacesKey);

                        foreach (string interfaceName in interfaceNames)
                        {
                            string interfacePath = $@"{TcpipInterfacesKey}\{interfaceName}";
                            CheckRegistryKey(interfacePath, "Hostname");
                            CheckRegistryKey(interfacePath, "NV Hostname");
                        }
                    }
                }

                CheckRegistryKey(ScsiBasePath, "");
                using (RegistryKey? scsiPorts = Registry.LocalMachine.OpenSubKey(ScsiBasePath))
                {
                    if (scsiPorts != null)
                    {
                        foreach (string port in scsiPorts.GetSubKeyNames())
                        {
                            string portPath = $@"{ScsiBasePath}\{port}";
                            CheckRegistryKey(portPath, "");

                            using RegistryKey? buses = Registry.LocalMachine.OpenSubKey(portPath);
                            if (buses == null)
                                continue;

                            foreach (string bus in buses.GetSubKeyNames())
                            {
                                string lunPath = $@"{portPath}\{bus}\Target Id 0\Logical Unit Id 0";
                                CheckRegistryKey(lunPath, "DeviceIdentifierPage");
                                CheckRegistryKey(lunPath, "Identifier");
                                CheckRegistryKey(lunPath, "InquiryData");
                                CheckRegistryKey(lunPath, "SerialNumber");
                            }
                        }
                    }
                }

                CheckRegistryKey(DiskPeripheralBasePath, "");
                using (RegistryKey? diskPeripherals = Registry.LocalMachine.OpenSubKey(DiskPeripheralBasePath))
                {
                    if (diskPeripherals != null)
                    {
                        foreach (string disk in diskPeripherals.GetSubKeyNames())
                        {
                            CheckRegistryKey($@"{DiskPeripheralBasePath}\{disk}", "Identifier");
                        }
                    }
                }

                CheckRegistryKey(@"SYSTEM\CurrentControlSet\Control\IDConfigDB\Hardware Profiles\0001", "HwProfileGuid");
                CheckRegistryKey(@"SOFTWARE\Microsoft\Cryptography", "MachineGuid");
                CheckRegistryKey(@"SOFTWARE\Microsoft\SQMClient", "MachineId");
                CheckRegistryKey(SystemInformationKey, "BIOSReleaseDate");
                CheckRegistryKey(SystemInformationKey, "BIOSVersion");
                CheckRegistryKey(SystemInformationKey, "ComputerHardwareId");
                CheckRegistryKey(SystemInformationKey, "ComputerHardwareIds");
                CheckRegistryKey(SystemInformationKey, "ComputerManufacturer");
                CheckRegistryKey(SystemInformationKey, "ComputerModel");
                CheckRegistryKey(SystemInformationKey, "InstallDate");
                CheckRegistryKey(SystemInformationKey, "SystemBiosMajorVersion");
                CheckRegistryKey(SystemInformationKey, "SystemBiosMinorVersion");
                CheckRegistryKey(SystemInformationKey, "SystemBiosVersion");
                CheckRegistryKey(SystemInformationKey, "SystemManufacturer");
                CheckRegistryKey(SystemInformationKey, "SystemProductName");
                CheckRegistryKey(SystemInformationKey, "SystemSku");
                CheckRegistryKey(SystemInformationKey, "SystemVersion");
                CheckRegistryKey(@"HARDWARE\DESCRIPTION\System\BIOS", "SystemSerialNumber");
                CheckRegistryKey(@"SYSTEM\CurrentControlSet\Control\Nsi\{eb004a03-9b1a-11d4-9123-0050047759bc}\26", "VariableId");
                CheckRegistryKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate", "SusClientId");
                CheckRegistryKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate", "SusClientIdValidation");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error to check the Registry-Key: " + ex.Message);
            }
        }

        public static void CheckRegistryKey(string keyPath, string valueName)
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(keyPath);
            if (key == null)
            {
                Console.WriteLine("Registry-Key not found: " + keyPath);
                return;
            }

            if (!string.IsNullOrEmpty(valueName))
            {
                if (key.GetValue(valueName) == null)
                    Console.WriteLine($"Registry-Key not found: {keyPath}\\{valueName}");
            }
            else if (key.SubKeyCount == 0)
            {
                Console.WriteLine("Registry-Key not found: " + keyPath);
            }
        }

        public static void SpoofInstallationID()
        {
            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", true);
                if (key == null)
                {
                    Console.WriteLine("[X] InstallationID registry key not found.");
                    return;
                }

                key.SetValue("InstallationID", Guid.NewGuid().ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine("[X] Start the spoofer in admin mode to spoof the Installation ID: " + ex.Message);
            }
        }

        public static void SpoofPCName()
        {
            using RegistryKey? computerName = Registry.LocalMachine.OpenSubKey(ComputerNameKey, true);
            using RegistryKey? activeComputerName = Registry.LocalMachine.OpenSubKey(ActiveComputerNameKey, true);
            using RegistryKey? tcpipParams = Registry.LocalMachine.OpenSubKey(TcpipParametersKey, true);
            using RegistryKey? tcpipInterfaces = Registry.LocalMachine.OpenSubKey(TcpipInterfacesKey, true);

            if (computerName == null || activeComputerName == null || tcpipParams == null || tcpipInterfaces == null)
            {
                Console.WriteLine("[X] One or more required registry keys were not found.");
                return;
            }

            string randomName = RandomId(8);

            computerName.SetValue("ComputerName", randomName);
            computerName.SetValue("ActiveComputerName", randomName);
            computerName.SetValue("ComputerNamePhysicalDnsDomain", "");

            activeComputerName.SetValue("ComputerName", randomName);
            activeComputerName.SetValue("ActiveComputerName", randomName);
            activeComputerName.SetValue("ComputerNamePhysicalDnsDomain", "");

            tcpipParams.SetValue("Hostname", randomName);
            tcpipParams.SetValue("NV Hostname", randomName);

            foreach (string interfaceKeyName in tcpipInterfaces.GetSubKeyNames())
            {
                using RegistryKey? interfaceSubKey = tcpipInterfaces.OpenSubKey(interfaceKeyName, true);
                if (interfaceSubKey == null)
                    continue;

                interfaceSubKey.SetValue("Hostname", randomName);
                interfaceSubKey.SetValue("NV Hostname", randomName);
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
                int position = positions[i];
                if (i == 1)
                    result[position] = windows[Random.Shared.Next(windows.Length)];
                else
                    result[position] = chars[Random.Shared.Next(chars.Length)];
            }

            return new string(result);
        }

        public static bool Enable_LocalAreaConection(string adapterId, bool enable = true)
        {
            string? interfaceName = null;
            foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (string.Equals(networkInterface.Id, adapterId, StringComparison.OrdinalIgnoreCase))
                {
                    interfaceName = networkInterface.Name;
                    break;
                }
            }

            if (interfaceName == null)
            {
                Console.WriteLine($"[X] Network adapter not found: {adapterId}");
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
                Console.WriteLine($"[X] Failed to change adapter state: {ex.Message}");
                return false;
            }
        }

        public static void SpoofDisks()
        {
            using RegistryKey? scsiPorts = Registry.LocalMachine.OpenSubKey(ScsiBasePath);
            if (scsiPorts == null)
            {
                Console.WriteLine("[X] Scsi registry key not found.");
            }
            else
            {
                foreach (string port in scsiPorts.GetSubKeyNames())
                {
                    using RegistryKey? scsiBuses = Registry.LocalMachine.OpenSubKey($@"{ScsiBasePath}\{port}");
                    if (scsiBuses == null)
                        continue;

                    foreach (string bus in scsiBuses.GetSubKeyNames())
                    {
                        using RegistryKey? scsiBus = Registry.LocalMachine.OpenSubKey(
                            $@"{ScsiBasePath}\{port}\{bus}\Target Id 0\Logical Unit Id 0", true);
                        if (scsiBus == null)
                            continue;

                        object? deviceTypeValue = scsiBus.GetValue("DeviceType");
                        if (!string.Equals(deviceTypeValue?.ToString(), "DiskPeripheral", StringComparison.OrdinalIgnoreCase))
                            continue;

                        string identifier = RandomId(14);
                        string serialNumber = RandomId(14);

                        scsiBus.SetValue("DeviceIdentifierPage", Encoding.UTF8.GetBytes(serialNumber));
                        scsiBus.SetValue("Identifier", identifier);
                        scsiBus.SetValue("InquiryData", Encoding.UTF8.GetBytes(identifier));
                        scsiBus.SetValue("SerialNumber", serialNumber);
                    }
                }
            }

            using RegistryKey? diskPeripherals = Registry.LocalMachine.OpenSubKey(DiskPeripheralBasePath);
            if (diskPeripherals == null)
            {
                Console.WriteLine("[X] DiskPeripheral registry key not found.");
                return;
            }

            foreach (string disk in diskPeripherals.GetSubKeyNames())
            {
                using RegistryKey? diskPeripheral = Registry.LocalMachine.OpenSubKey($@"{DiskPeripheralBasePath}\{disk}", true);
                if (diskPeripheral == null)
                    continue;

                diskPeripheral.SetValue("Identifier", $"{RandomId(8)}-{RandomId(8)}-A");
            }
        }

        public static void SpoofGUIDs()
        {
            using (RegistryKey? hardwareGuid = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\IDConfigDB\Hardware Profiles\0001", true))
            {
                if (hardwareGuid == null)
                    Console.WriteLine("[X] Hardware profiles registry key not found.");
                else
                    hardwareGuid.SetValue("HwProfileGuid", $"{{{Guid.NewGuid()}}}");
            }

            using (RegistryKey? machineGuid = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography", true))
            {
                if (machineGuid == null)
                    Console.WriteLine("[X] Cryptography registry key not found.");
                else
                    machineGuid.SetValue("MachineGuid", Guid.NewGuid().ToString());
            }

            using (RegistryKey? machineId = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\SQMClient", true))
            {
                if (machineId == null)
                    Console.WriteLine("[X] SQMClient registry key not found.");
                else
                    machineId.SetValue("MachineId", $"{{{Guid.NewGuid()}}}");
            }

            using (RegistryKey? systemInfo = Registry.LocalMachine.OpenSubKey(SystemInformationKey, true))
            {
                if (systemInfo == null)
                {
                    Console.WriteLine("[X] SystemInformation registry key not found.");
                }
                else
                {
                    int year = Random.Shared.Next(2000, 2023);
                    int month = Random.Shared.Next(1, 13);
                    int day = Random.Shared.Next(1, DateTime.DaysInMonth(year, month) + 1);
                    string biosDate = new DateTime(year, month, day).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

                    systemInfo.SetValue("BIOSReleaseDate", biosDate);
                    systemInfo.SetValue("BIOSVersion", RandomId(10));
                    systemInfo.SetValue("ComputerHardwareId", $"{{{Guid.NewGuid()}}}");
                    systemInfo.SetValue("ComputerHardwareIds", new[]
                    {
                        $"{{{Guid.NewGuid()}}}",
                        $"{{{Guid.NewGuid()}}}",
                        $"{{{Guid.NewGuid()}}}"
                    });
                    systemInfo.SetValue("SystemManufacturer", RandomId(15));
                    systemInfo.SetValue("SystemProductName", RandomId(6));
                }
            }

            using (RegistryKey? update = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate", true))
            {
                if (update == null)
                {
                    Console.WriteLine("[X] WindowsUpdate registry key not found.");
                }
                else
                {
                    update.SetValue("SusClientId", Guid.NewGuid().ToString());
                    update.SetValue("SusClientIdValidation", Encoding.UTF8.GetBytes(RandomId(25)));
                }
            }
        }

        public static void UbisoftCache()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string launcherPath = Path.Combine(programFilesX86, "Ubisoft", "Ubisoft Game Launcher");

            DeleteDirectoryContents(Path.Combine(launcherPath, "cache"));
            DeleteDirectoryContents(Path.Combine(launcherPath, "logs"));
            DeleteDirectoryContents(Path.Combine(localAppData, "Ubisoft Game Launcher", "spool"));
        }

        private static void DeleteDirectoryContents(string path)
        {
            if (!Directory.Exists(path))
                return;

            foreach (string file in Directory.GetFiles(path))
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[X] Could not delete '{file}': {ex.Message}");
                }
            }

            foreach (string directory in Directory.GetDirectories(path))
            {
                try
                {
                    Directory.Delete(directory, true);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[X] Could not delete '{directory}': {ex.Message}");
                }
            }
        }

        public static void DeleteValorantCache()
        {
            string valorantPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VALORANT", "saved");
            DeleteDirectoryContents(valorantPath);
        }

        public static bool SpoofMAC()
        {
            bool err = false;
            bool processedAdapter = false;

            using RegistryKey? networkAdapters = Registry.LocalMachine.OpenSubKey(NetworkClassKey);
            if (networkAdapters == null)
            {
                Console.WriteLine("[X] Network adapters registry key not found.");
                return true;
            }

            foreach (string adapter in networkAdapters.GetSubKeyNames())
            {
                if (adapter.Equals("Properties", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    using RegistryKey? networkAdapter = Registry.LocalMachine.OpenSubKey($@"{NetworkClassKey}\{adapter}", true);
                    if (networkAdapter == null || networkAdapter.GetValue("BusType") == null)
                        continue;

                    string? adapterId = networkAdapter.GetValue("NetCfgInstanceId")?.ToString();
                    if (string.IsNullOrEmpty(adapterId))
                        continue;

                    processedAdapter = true;
                    bool disableOk = Enable_LocalAreaConection(adapterId, false);
                    if (!disableOk)
                        err = true;

                    try
                    {
                        networkAdapter.SetValue("NetworkAddress", RandomMac());
                    }
                    finally
                    {
                        if (!Enable_LocalAreaConection(adapterId, true) && disableOk)
                            err = true;
                    }
                }
                catch (SecurityException)
                {
                    Console.WriteLine("\n[X] Start the spoofer in admin mode to spoof your MAC address!");
                    err = true;
                    break;
                }
                catch (UnauthorizedAccessException)
                {
                    Console.WriteLine("\n[X] Start the spoofer in admin mode to spoof your MAC address!");
                    err = true;
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n[X] Error spoofing adapter '{adapter}': {ex.Message}");
                    err = true;
                }
            }

            if (!processedAdapter)
                Console.WriteLine("[X] No suitable network adapters were found.");
            return err || !processedAdapter;
        }

        public static void SpoofGPU()
        {
            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(GpuKeyName, true);
                if (key == null)
                {
                    Console.WriteLine("[X] GPU registry key not found.");
                    return;
                }

                string newHardwareID = "PCIVEN_8086&DEV_1234&SUBSYS_5678ABCD&REV_01";
                key.SetValue("HardwareID", newHardwareID);
                key.SetValue("CompatibleIDs", new string[] { newHardwareID });
                key.SetValue("Driver", "pci.sys");
                key.SetValue("ConfigFlags", 0x00000000, RegistryValueKind.DWord);
                key.SetValue("ClassGUID", "{4d36e968-e325-11ce-bfc1-08002be10318}");
                key.SetValue("Class", "Display");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[X] Start the spoofer in admin mode to spoof the GPU ID: " + ex.Message);
            }
        }

        public static void SpoofEFIVariableId()
        {
            try
            {
                using RegistryKey? efiVariables = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Nsi\{eb004a03-9b1a-11d4-9123-0050047759bc}\26", true);
                if (efiVariables == null)
                {
                    Console.WriteLine("\n[X] EFI variable registry key not found.");
                    return;
                }

                efiVariables.SetValue("VariableId", Guid.NewGuid().ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n[X] Start the spoofer in admin mode to spoof the EFI variable ID: " + ex.Message);
            }
        }

        public static void SpoofSMBIOSSerialNumber()
        {
            try
            {
                using RegistryKey? smbiosData = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS", true);
                if (smbiosData == null)
                {
                    Console.WriteLine("\n[X] Cannot find the SMBIOS registry key.");
                    return;
                }

                smbiosData.SetValue("SystemSerialNumber", RandomId(10));
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n[X] Start the spoofer in admin mode to spoof the SMBIOS serial number: " + ex.Message);
            }
        }

        public static void DisplaySystemData()
        {
            Console.WriteLine("System Data:");
            Console.WriteLine("------------------------------------------------");

            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                string? installationID = key?.GetValue("InstallationID") as string;
                Console.WriteLine("Installation ID:   " + installationID);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving Installation ID: " + ex.Message);
            }

            try
            {
                using RegistryKey? machineGuidKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                string? machineGuid = machineGuidKey?.GetValue("MachineGuid") as string;
                Console.WriteLine("Machine GUID:      " + machineGuid);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving Machine GUID: " + ex.Message);
            }

            try
            {
                foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    PhysicalAddress physicalAddress = networkInterface.GetPhysicalAddress();
                    Console.WriteLine("MAC ID (" + networkInterface.Name + "):     " + physicalAddress.ToString());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving MAC ID: " + ex.Message);
            }

            try
            {
                using RegistryKey? computerName = Registry.LocalMachine.OpenSubKey(ComputerNameKey);
                string? pcName = computerName?.GetValue("ComputerName") as string;
                Console.WriteLine("PC Name:           " + pcName);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving PC Name: " + ex.Message);
            }

            try
            {
                using RegistryKey? gpuKey = Registry.LocalMachine.OpenSubKey(GpuKeyName);
                object? hardwareIdValue = gpuKey?.GetValue("HardwareID");
                string hardwareId = hardwareIdValue switch
                {
                    string value => value,
                    string[] values => string.Join(", ", values),
                    _ => "Unknown"
                };
                Console.WriteLine("GPU ID:            " + hardwareId);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving GPU ID: " + ex.Message);
            }

            try
            {
                using RegistryKey? cpuKey = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                string cpuName = (cpuKey?.GetValue("ProcessorNameString") as string)?.Trim() ?? "Unknown";
                Console.WriteLine($"CPU Information:   {cpuName} ({Environment.ProcessorCount} logical processors)");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving CPU Information: " + ex.Message);
            }

            try
            {
                long totalMemory = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
                Console.WriteLine($"Memory Information: {totalMemory / (1024 * 1024)} MB");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving Memory Information: " + ex.Message);
            }
        }

        public static void Menu()
        {
            while (true)
            {
                ShowBanner();
                Console.Write("  Select an option: ");
                string? input = Console.ReadLine();
                if (input == null)
                    return;

                try
                {
                    switch (input.Trim().ToLowerInvariant())
                    {
                        case "1":
                        SpoofDisks();
                        Console.WriteLine("\n  [+] Disks spoofed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "2":
                        SpoofGUIDs();
                        Console.WriteLine("\n  [+] GUIDs spoofed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "3":
                        if (SpoofMAC())
                            Console.WriteLine("  [!] MAC address spoofing finished with errors");
                        else
                            Console.WriteLine("  [+] MAC address spoofed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "4":
                        UbisoftCache();
                        Console.WriteLine("\n  [+] Ubisoft Cache deleted");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "5":
                        DeleteValorantCache();
                        Console.WriteLine("\n  [+] Valorant Cache deleted");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "6":
                        SpoofGPU();
                        Console.WriteLine("\n  [+] GPU ID Spoofed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "7":
                        SpoofPCName();
                        Console.WriteLine("\n  [+] PC name spoofed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "8":
                        SpoofInstallationID();
                        Console.WriteLine("\n  [+] Installation ID spoofed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "9":
                        SpoofEFIVariableId();
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "10":
                        SpoofSMBIOSSerialNumber();
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "11":
                        CheckRegistryKeys();
                        ClearConsoleAfterDelay(6000);
                        break;

                    case "12":
                        DisplaySystemData();
                        ClearConsoleAfterDelay(6000);
                        break;

                    case "13":
                        SpoofDisks();
                        SpoofGUIDs();
                        SpoofMAC();
                        UbisoftCache();
                        DeleteValorantCache();
                        SpoofGPU();
                        SpoofPCName();
                        SpoofEFIVariableId();
                        SpoofSMBIOSSerialNumber();
                        SpoofInstallationID();
                        Console.WriteLine("\n  [+] All commands executed");
                        ClearConsoleAfterDelay(3000);
                        break;

                    case "exit":
                        return;

                        default:
                            Console.WriteLine("\n  [X] Invalid option!");
                            ClearConsoleAfterDelay(3000);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("\n  [X] " + ex.Message);
                    ClearConsoleAfterDelay(3000);
                }
            }
        }

        private static void ShowBanner()
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
            }

            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine("███████╗██████╗  ██████╗  ██████╗ ███████╗██╗   ██╗      ");
            Console.WriteLine("██╔════╝██╔══██╗██╔═══██╗██╔═══██╗██╔════╝╚██╗ ██╔╝      ");
            Console.WriteLine("███████╗██████╔╝██║   ██║██║   ██║█████╗   ╚████╔╝       ");
            Console.WriteLine("╚════██║██╔═══╝ ██║   ██║██║   ██║██╔══╝    ╚██╔╝        ");
            Console.WriteLine("███████║██║     ╚██████╔╝╚██████╔╝██║        ██║         ");
            Console.WriteLine("╚══════╝╚═╝      ╚═════╝  ╚═════╝ ╚═╝        ╚═╝         ");
            Console.WriteLine("https://github.com/SecHex                                ");
            Console.WriteLine("                                            ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("[1] Spoof HWID                       [7] Spoof PC Name            ");
            Console.WriteLine("[2] Spoof GUID                       [8] Spoof Installation ID    ");
            Console.WriteLine("[3] Spoof MAC ID                     [9] Spoof EFI                ");
            Console.WriteLine("[4] Delete UBI Cache                 [10] Spoof SMBIOS            ");
            Console.WriteLine("[5] Delete Valorant Cache                   ");
            Console.WriteLine("[6] Spoof GPU ID                            ");
            Console.WriteLine("                                            ");
            Console.WriteLine("[11] Check Registry Paths                   ");
            Console.WriteLine("[12] Get System informations                ");
            Console.WriteLine("[13] Spoof all                              ");
            Console.WriteLine("[exit] Exit                                 ");
            Console.WriteLine("  ");
        }

        private static void ClearConsoleAfterDelay(int delayMilliseconds)
        {
            Thread.Sleep(delayMilliseconds);
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
            }
        }

        static void Main()
        {
            Console.Title = "SecHex | V1.3 | Open Source | github/SecHex";
            Menu();
        }
    }
}
