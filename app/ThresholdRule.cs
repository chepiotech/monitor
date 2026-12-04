// Core
using System;

namespace Chepio.Monitor
{
    internal enum ReadingState { Missing, Unrated, Normal, Warning, Critical }

    internal sealed class ThresholdRule
    {
        internal readonly double Warning, Critical;
        internal readonly bool Lower;
        internal readonly string Source;
        internal ThresholdRule(double warning, double critical, bool lower, string source)
        {
            Warning = warning; Critical = critical; Lower = lower; Source = source;
        }
        internal static bool Valid(double warning, double critical, bool lower)
        {
            return !Double.IsNaN(warning) && !Double.IsInfinity(warning) && !Double.IsNaN(critical) && !Double.IsInfinity(critical) &&
                (lower ? warning > critical : warning < critical);
        }
        internal static ReadingState Classify(double? sample, ThresholdRule rule)
        {
            if (!sample.HasValue || Double.IsNaN(sample.Value) || Double.IsInfinity(sample.Value)) return ReadingState.Missing;
            if (rule == null) return ReadingState.Unrated;
            if (rule.Lower ? sample <= rule.Critical : sample >= rule.Critical) return ReadingState.Critical;
            if (rule.Lower ? sample <= rule.Warning : sample >= rule.Warning) return ReadingState.Warning;
            return ReadingState.Normal;
        }
        private const string Preset = "Профиль подсветки приложения";
        private static readonly ThresholdRule Usage = new ThresholdRule(85,95,false,Preset);
        private static readonly ThresholdRule Frames = new ThresholdRule(50,30,true,Preset);
        internal static ThresholdRule Summary(string id) { return id == "FPS" ? Frames : Usage; }
        internal static ThresholdRule ForSensor(Device device, Reading reading)
        {
            if (reading.Kind != "Temperature") return reading.Kind == "Load" ? Usage : null;
            if (device.Kind == "Storage" && reading.Name == "Composite Temperature" || device.Kind == "Memory")
            {
                bool disk = device.Kind == "Storage";
                double? warn = device.Preferred("Temperature", disk ? "Warning Temperature" : "Thermal Sensor High Limit");
                double? crit = device.Preferred("Temperature", disk ? "Critical Temperature" : "Thermal Sensor Critical High Limit");
                if (warn > 0 && crit > warn) return new ThresholdRule(warn.Value, crit.Value, false, "Пороги, сообщённые устройством");
            }
            if (device.Kind == "Cpu" && device.Name.IndexOf("Ryzen 7 9800X3D", StringComparison.OrdinalIgnoreCase) >= 0)
                return new ThresholdRule(85,95,false,"Максимум AMD 95 °C, предупреждение приложения за 10 °C");
            if (reading.Name == "GPU Core" && device.Name.IndexOf("GeForce RTX 5080", StringComparison.OrdinalIgnoreCase) >= 0)
                return new ThresholdRule(78,88,false,"Максимум эталонной NVIDIA RTX 5080 — 88 °C, предупреждение приложения за 10 °C");
            if (device.Kind == "Storage") return new ThresholdRule(65,75,false,Preset);
            if (device.Kind == "Memory") return new ThresholdRule(55,75,false,Preset);
            if (device.Kind == "Cpu") return new ThresholdRule(80,90,false,Preset);
            if (device.IsGpu) return reading.Name.IndexOf("Memory",StringComparison.OrdinalIgnoreCase) >= 0 ?
                new ThresholdRule(85,95,false,Preset) : new ThresholdRule(75,85,false,Preset);
            return new ThresholdRule(70,85,false,Preset);
        }
    }
}
