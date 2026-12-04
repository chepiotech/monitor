// Core
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Chepio.Monitor
{
    internal sealed class WidgetSensor
    {
        internal string Key, Group, Device, ShortDevice, Name, Kind;
        internal string Text = "—";
        internal double? Number;
        internal ThresholdRule Automatic;
        internal int Generation = -1;
        internal static bool IsTemperatureKey(string key) { return key.StartsWith("t:", StringComparison.Ordinal); }
        internal bool Temperature { get { return IsTemperatureKey(Key); } }
        internal string Description { get { return Device + " · " + Name + " (" + Kind + ")"; } }
        internal string Caption
        {
            get
            {
                string label;
                switch (Name)
                {
                    case "Core (Tctl/Tdie)": case "Core (Tdie)": label = "Кристалл"; break;
                    case "CPU Package": label = "Пакет"; break;
                    case "GPU Core": case "CPU Core": label = "Ядро"; break;
                    case "GPU Memory Junction": label = "Память"; break;
                    case "GPU Hot Spot": label = "Hot Spot"; break;
                    case "GPU VR SoC": label = "SoC"; break;
                    case "Composite Temperature": label = "Общая"; break;
                    case "System": label = "Система"; break;
                    case "Chipset": label = "Чипсет"; break;
                    default: label = Name.Replace("Temperature #", "Датчик ").Replace(" (Tdie)", ""); break;
                }
                return ShortDevice + " · " + label;
            }
        }
    }

    internal sealed class WidgetSensors
    {
        private readonly Dictionary<string, WidgetSensor> channels = new Dictionary<string, WidgetSensor>(StringComparer.Ordinal);
        private HardwareSnapshot previous;
        private int generation;
        internal int Revision { get; private set; }
        internal bool HasSample { get { return previous != null; } }
        internal WidgetSensors(WidgetSelection options) { foreach (var sensor in options.Remembered) channels[sensor.Key] = sensor; }
        internal IEnumerable<WidgetSensor> Ordered { get { return channels.Values.OrderBy(s => s.Group, StringComparer.Ordinal)
            .ThenByDescending(s => s.Temperature).ThenBy(s => s.Key, StringComparer.Ordinal); } }
        internal string Value(WidgetSensor sensor) { return sensor.Generation == generation ? sensor.Text : "—"; }
        internal double? Number(WidgetSensor sensor) { return sensor.Generation == generation ? sensor.Number : null; }
        internal WidgetSensor Thermometer(Reading reading)
        {
            WidgetSensor sensor;
            return reading != null && channels.TryGetValue("t:" + reading.Id, out sensor) ? sensor : null;
        }

        private static readonly string[] TemperatureSettings = { "limit", "threshold", "resolution", "distance", "warning", "critical", "offset", "target", "tjmax", "tjunction max", "trip point" };
        internal static bool CurrentTemperature(string name)
        {
            return !TemperatureSettings.Any(word => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        private static string Family(string kind)
        {
            if (kind.StartsWith("Gpu", StringComparison.Ordinal)) return "GPU";
            switch (kind)
            {
                case "Cpu": return "CPU";
                case "Memory": return "RAM";
                case "Storage": return "Диск";
                case "Motherboard": case "SuperIO": return "Плата";
                case "Network": return "Сеть";
                case "Psu": return "БП";
                case "Battery": return "Батарея";
                case "Cooler": return "Охлаждение";
                default: return kind;
            }
        }
        internal void Update(HardwareSnapshot snapshot)
        {
            if (Object.ReferenceEquals(previous, snapshot)) return;
            previous = snapshot;
            generation++;
            if (snapshot == null) return;
            var families = snapshot.Devices.Where(d => d.Readings.Any(r => r.Id != null)).GroupBy(d => Family(d.Kind));
            foreach (var family in families)
            {
                var devices = family.OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
                for (int i = 0; i < devices.Count; i++)
                {
                    var device = devices[i];
                    string shortName = family.Key + (devices.Count > 1 ? " " + (i + 1) : "");
                    foreach (var r in device.Readings)
                    {
                        if (r.Id == null || (r.Kind == "Temperature" && !CurrentTemperature(r.Name))) continue;
                        bool temperature = r.Kind == "Temperature";
                        string key = (temperature ? "t:" : "s:") + r.Id;
                        WidgetSensor sensor;
                        if (!channels.TryGetValue(key, out sensor)) { sensor = new WidgetSensor { Key = key }; channels.Add(key, sensor); }
                        if (sensor.Device != device.Name || sensor.ShortDevice != shortName || sensor.Name != r.Name || sensor.Kind != r.Kind)
                        {
                            sensor.Device = device.Name; sensor.Group = device.Id; sensor.ShortDevice = shortName; sensor.Name = r.Name; sensor.Kind = r.Kind;
                            Revision++;
                        }
                        sensor.Generation = generation;
                        sensor.Number = r.Value;
                        sensor.Automatic = ThresholdRule.ForSensor(device, r);
                        sensor.Text = temperature && r.Value.HasValue ? r.Value.Value.ToString("0", CultureInfo.CurrentCulture) + " °C" : r.Text;
                    }
                }
            }
        }
    }
}
