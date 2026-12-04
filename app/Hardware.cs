// Core
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using Microsoft.Win32;
using LibreHardwareMonitor.Hardware;

namespace Chepio.Monitor
{
    internal sealed class Reading
    {
        internal string Id, Kind;
        internal double? Value;
        public string Name { get; set; }
        public string Text { get; set; }
    }

    internal sealed class Device
    {
        internal string Id, Kind;
        public string Name { get; set; }
        public List<Reading> Readings { get; private set; }
        internal Device() { Readings = new List<Reading>(); }
        internal bool IsGpu { get { return Kind.StartsWith("Gpu", StringComparison.Ordinal); } }
        private Reading PreferredReading(string kind, params string[] names)
        {
            foreach (string name in names)
            {
                var match = Readings.FirstOrDefault(r => r.Kind == kind && r.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && r.Value.HasValue);
                if (match != null) return match;
            }
            return null;
        }
        internal double? Preferred(string kind, params string[] names)
        {
            var reading = PreferredReading(kind, names);
            return reading == null ? null : reading.Value;
        }
        internal Reading CpuThermometer
        {
            get
            {
                return PreferredReading("Temperature", "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "CPU CCD1 (Tdie)", "Core Max")
                    ?? Readings.Where(r => r.Kind == "Temperature" && r.Value.HasValue && WidgetSensors.CurrentTemperature(r.Name))
                               .OrderByDescending(r => r.Value).FirstOrDefault();
            }
        }
        internal double? GpuLoad
        {
            get
            {
                return Preferred("Load", "GPU Core", "D3D 3D", "GPU 3D", "GPU Core Load")
                    ?? Readings.Where(r => r.Kind == "Load" && r.Name.StartsWith("D3D ", StringComparison.OrdinalIgnoreCase)).Select(r => r.Value).Max();
            }
        }
        internal Reading GpuThermometer { get { return PreferredReading("Temperature", "GPU Core", "GPU Temperature", "GPU Hot Spot"); } }
        internal double? CpuTemp { get { var r = CpuThermometer; return r == null ? null : r.Value; } }
        internal double? GpuTemp { get { var r = GpuThermometer; return r == null ? null : r.Value; } }
        public override string ToString() { return Name; }
    }

    internal sealed class HardwareSnapshot
    {
        internal readonly List<Device> Devices = new List<Device>();
        internal readonly List<string> Errors = new List<string>();
        internal DateTime TimeUtc;
        internal Device Cpu { get { return Devices.FirstOrDefault(d => d.Kind == "Cpu"); } }
        internal Device Gpu { get { return Devices.Where(d => d.IsGpu).OrderByDescending(d => d.GpuLoad ?? -1)
            .ThenByDescending(d => d.GpuTemp.HasValue).ThenByDescending(d => d.Preferred("SmallData", "GPU Memory Total") ?? 0).FirstOrDefault(); } }
    }

    internal sealed class HardwareReader : IDisposable
    {
        private readonly Computer computer = new Computer();
        private readonly List<Device> inventory = new List<Device>();
        private readonly List<string> startupErrors = new List<string>();
        private readonly bool hasPawnIO = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\PawnIO", "ImagePath", null) != null;
        private static readonly Dictionary<string, string> Units = new Dictionary<string, string> {
            {"Voltage","В"}, {"Current","А"}, {"Power","Вт"}, {"Clock","МГц"}, {"Temperature","°C"}, {"Load","%"},
            {"Frequency","Гц"}, {"Fan","об/мин"}, {"Flow","л/ч"}, {"Control","%"}, {"Level","%"}, {"Factor","×"},
            {"Data","ГиБ"}, {"SmallData","МиБ"}, {"TimeSpan","с"}, {"Timing","нс"}, {"Energy","мВт·ч"},
            {"Noise","дБА"}, {"Conductivity","мкСм/см"}, {"Humidity","%"}
        };

        internal HardwareReader()
        {
            computer.Open();
            Enable("CPU", () => computer.IsCpuEnabled = true);
            Enable("GPU", () => computer.IsGpuEnabled = true);
            Enable("RAM", () => computer.IsMemoryEnabled = true);
            Enable("Плата", () => computer.IsMotherboardEnabled = true);
            Enable("Диски", () => computer.IsStorageEnabled = true);
            Enable("Сеть", () => computer.IsNetworkEnabled = true);
            Enable("Охлаждение", () => computer.IsControllerEnabled = true);
            Enable("Батарея", () => computer.IsBatteryEnabled = true);
            Enable("Питание", () => computer.IsPsuEnabled = true);
            Enable("Измерители питания", () => computer.IsPowerMonitorEnabled = true);
            Enable("Модули памяти", ReadMemoryModules);
        }

        private void Enable(string name, Action action)
        {
            try { action(); }
            catch (Exception ex) { startupErrors.Add(name + " · " + ex.GetBaseException().Message); }
        }

        private void ReadMemoryModules()
        {
            using (var search = new ManagementObjectSearcher("SELECT DeviceLocator, Manufacturer, PartNumber, Capacity, ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
            using (var rows = search.Get())
            foreach (ManagementObject row in rows)
            using (row)
            {
                string slot = Convert.ToString(row["DeviceLocator"]).Trim();
                var device = new Device { Id = "dimm/" + inventory.Count, Kind = "Dimm", Name = "DIMM · " + slot };
                AddText(device, "Производитель", Convert.ToString(row["Manufacturer"]).Trim());
                AddText(device, "Модель", Convert.ToString(row["PartNumber"]).Trim());
                ulong size;
                if (UInt64.TryParse(Convert.ToString(row["Capacity"]), out size)) AddText(device, "Ёмкость", (size / 1073741824.0).ToString("0.#") + " ГиБ");
                uint speed;
                if (UInt32.TryParse(Convert.ToString(row["ConfiguredClockSpeed"]), out speed) && speed > 0) AddText(device, "Настроенная скорость", speed + " МТ/с");
                inventory.Add(device);
            }
        }

        private static void AddText(Device device, string name, string text)
        {
            if (!String.IsNullOrWhiteSpace(text)) device.Readings.Add(new Reading { Name = name, Text = text });
        }

        internal HardwareSnapshot Read()
        {
            var snapshot = new HardwareSnapshot();
            snapshot.Errors.AddRange(startupErrors);
            foreach (IHardware item in computer.Hardware) Collect(item, snapshot);
            if (snapshot.Cpu == null)
            {
                string name = Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "CPU"));
                snapshot.Devices.Add(new Device { Id = "windows/cpu", Kind = "Cpu", Name = name.Trim() });
            }
            snapshot.Devices.AddRange(inventory);
            if (!snapshot.Devices.Any(d => d.Kind == "Storage")) ReadWindowsDisks(snapshot);
            foreach (DriveInfo drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            {
                try
                {
                    if (!drive.IsReady || drive.TotalSize == 0) continue;
                    var volume = new Device { Id = "volume/" + drive.Name, Name = drive.Name + "  " + drive.VolumeLabel, Kind = "Volume" };
                    AddText(volume, "Ёмкость", (drive.TotalSize / 1073741824.0).ToString("0.#") + " ГиБ");
                    AddText(volume, "Свободно", (drive.AvailableFreeSpace / 1073741824.0).ToString("0.#") + " ГиБ");
                    AddText(volume, "Файловая система", drive.DriveFormat);
                    snapshot.Devices.Add(volume);
                }
                catch (Exception ex) { snapshot.Errors.Add(drive.Name + " · " + ex.Message); }
            }
            snapshot.TimeUtc = DateTime.UtcNow;
            return snapshot;
        }

        private static void ReadWindowsDisks(HardwareSnapshot snapshot)
        {
            try
            {
                using (var query = new ManagementObjectSearcher("SELECT Name, PercentIdleTime, DiskReadBytesPersec, DiskWriteBytesPersec FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk"))
                using (var rows = query.Get())
                foreach (ManagementObject row in rows)
                using (row)
                {
                    string name = Convert.ToString(row["Name"]);
                    if (name == "_Total") continue;
                    var device = new Device { Id = "disk/" + name, Name = "Диск " + name, Kind = "Storage" };
                    if (row["PercentIdleTime"] != null) AddNumber(device, device.Id + "/load", "Активное время", "Load", 100 - Math.Min(100, Convert.ToDouble(row["PercentIdleTime"])));
                    if (row["DiskReadBytesPersec"] != null) AddNumber(device, device.Id + "/read", "Чтение", "Throughput", Convert.ToDouble(row["DiskReadBytesPersec"]));
                    if (row["DiskWriteBytesPersec"] != null) AddNumber(device, device.Id + "/write", "Запись", "Throughput", Convert.ToDouble(row["DiskWriteBytesPersec"]));
                    snapshot.Devices.Add(device);
                }
            }
            catch (Exception ex) { snapshot.Errors.Add("Активность дисков · " + ex.Message); }
        }

        private void Collect(IHardware item, HardwareSnapshot snapshot)
        {
            string name = item.Name.Split('\0')[0].Trim();
            var device = new Device { Id = item.Identifier.ToString(), Name = name, Kind = item.HardwareType.ToString() };
            snapshot.Devices.Add(device);
            try
            {
                item.Update();
                foreach (ISensor sensor in item.Sensors)
                {
                    string kind = sensor.SensorType.ToString();
                    float? raw = sensor.Value;
                    double? value = raw.HasValue && !Single.IsNaN(raw.Value) && !Single.IsInfinity(raw.Value) ? (double?)raw.Value : null;
                    // This AMD register reads as zero when the low-level driver is unavailable.
                    if (item.HardwareType == HardwareType.Cpu && kind == "Temperature" && value == 0 &&
                        (!hasPawnIO || sensor.Name == "Core (Tctl/Tdie)")) value = null;
                    AddNumber(device, sensor.Identifier.ToString(), sensor.Name, kind, value);
                }
                foreach (IHardware sub in item.SubHardware) Collect(sub, snapshot);
            }
            catch (Exception ex) { snapshot.Errors.Add(item.Name + " · " + ex.GetBaseException().Message); }
        }

        private static void AddNumber(Device device, string id, string name, string kind, double? value)
        {
            device.Readings.Add(new Reading { Id = id, Name = name, Kind = kind, Value = value, Text = Format(kind, value) });
        }

        internal static string Unit(string kind)
        {
            string unit;
            return kind == "Throughput" ? "Б/с" : Units.TryGetValue(kind, out unit) ? unit : "";
        }
        private static string Format(string kind, double? value)
        {
            if (!value.HasValue) return "—";
            double number = value.Value;
            string unit;
            if (kind == "Throughput")
            {
                unit = "Б/с";
                if (Math.Abs(number) >= 1048576) { number /= 1048576; unit = "МиБ/с"; }
                else if (Math.Abs(number) >= 1024) { number /= 1024; unit = "КиБ/с"; }
            }
            else if (!Units.TryGetValue(kind, out unit)) unit = "";
            return number.ToString(kind == "Voltage" ? "0.000" : "0.#", CultureInfo.CurrentCulture) + " " + unit;
        }

        public void Dispose() { computer.Close(); }
    }
}
