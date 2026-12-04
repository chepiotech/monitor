// Core
using System;
using System.Linq;

namespace Chepio.Monitor
{
    internal static class WidgetSelectionTest
    {
        private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        private static HardwareSnapshot Sample(bool withSecond)
        {
            var snapshot = new HardwareSnapshot();
            foreach (var id in withSecond ? new[] { "disk/0", "disk/1" } : new[] { "disk/0" })
            {
                var disk = new Device { Id = id, Name = "Identical SSD", Kind = "Storage" };
                disk.Readings.Add(new Reading { Id = id + "/temp/0", Kind = "Temperature", Name = "Composite Temperature", Value = 38, Text = "38 °C" });
                disk.Readings.Add(new Reading { Id = id + "/temp/1", Kind = "Temperature", Name = "Warning Temperature", Value = 82, Text = "82 °C" });
                disk.Readings.Add(new Reading { Id = id + "/load/0", Kind = "Load", Name = "Activity", Value = 0, Text = "0 %" });
                snapshot.Devices.Add(disk);
            }
            return snapshot;
        }
        public static void Main()
        {
            var selection = new WidgetSelection();
            selection.Read(null);
            var catalog = new WidgetSensors(selection);
            catalog.Update(Sample(true));
            var temperatures = catalog.Ordered.Where(s => s.Temperature).ToList();
            Check(temperatures.Count == 2 && temperatures.All(s => selection.Shows(s.Key)), "Default temperatures or threshold exclusion failed");
            Check(temperatures[0].Caption != temperatures[1].Caption && temperatures[0].Key != temperatures[1].Key, "Identical disks confused");
            Check(!WidgetSensors.CurrentTemperature("Thermal Sensor High Limit") && !WidgetSensors.CurrentTemperature("Temperature Sensor Resolution") &&
                WidgetSensors.CurrentTemperature("Core Max"), "Temperature metadata classification failed");
            selection.Set(temperatures[0].Key, false, temperatures[0]);
            var extra = catalog.Ordered.Last(s => !s.Temperature);
            selection.Set(extra.Key, true, extra); selection.Set("FPS", false, null);
            var restored = new WidgetSelection(); restored.Read(selection.Write());
            Check(!restored.Shows(temperatures[0].Key) && restored.Shows(temperatures[1].Key) && restored.Shows(extra.Key) && !restored.Shows("FPS"), "Choices failed to persist");
            var reconnected = new WidgetSensors(restored);
            var saved = reconnected.Ordered.Single(s => s.Key == extra.Key);
            Check(reconnected.Value(saved) == "—", "Offline channel acquired a value");
            reconnected.Update(Sample(true)); Check(reconnected.Value(saved) == "0 %", "Zero load lost");
            reconnected.Update(Sample(false)); Check(reconnected.Value(saved) == "—", "Disconnected channel retained stale reading");
            reconnected.Update(Sample(true)); Check(reconnected.Value(saved) == "0 %", "Reconnect lost selection");
            restored.SetTemperatures(false); Check(!restored.Shows(temperatures[1].Key) && restored.Shows(extra.Key), "Bulk selection changed extra sensors");
            restored.SetTemperatures(true); Check(restored.Shows(temperatures[0].Key) && !restored.Shows("FPS"), "Restoring temperatures changed summary");
            Console.WriteLine("PASS: temperature classification, stable IDs, XML migration, selection and reconnect");
            var sample = Sample(true);
            var disk = sample.Devices[0];
            disk.Readings.Add(new Reading { Id = "disk/0/temp/critical", Name = "Critical Temperature", Kind = "Temperature", Value = 87, Text = "87 °C" });
            var rule = ThresholdRule.ForSensor(disk, disk.Readings[0]);
            Check(rule.Warning == 82 && rule.Critical == 87, "Device thresholds lost");
            Check(ThresholdRule.Classify(81.99,rule) == ReadingState.Normal && ThresholdRule.Classify(82,rule) == ReadingState.Warning &&
                ThresholdRule.Classify(86.99,rule) == ReadingState.Warning && ThresholdRule.Classify(87,rule) == ReadingState.Critical, "High boundary colors incorrect");
            var fps = ThresholdRule.Summary("FPS");
            Check(ThresholdRule.Classify(51,fps) == ReadingState.Normal && ThresholdRule.Classify(50,fps) == ReadingState.Warning &&
                ThresholdRule.Classify(30,fps) == ReadingState.Critical && ThresholdRule.Classify(null,fps) == ReadingState.Missing, "Low boundary or missing color incorrect");
            Check(ThresholdRule.Classify(0,null) == ReadingState.Unrated && !ThresholdRule.Valid(80,80,false) &&
                !ThresholdRule.Valid(Double.NaN,90,false), "Invalid threshold accepted");
            selection.Rules[temperatures[0].Key] = new ThresholdRule(45,55,false,"test");
            var persisted = new WidgetSelection(); persisted.Read(selection.Write());
            Check(persisted.Rule(temperatures[0].Key,rule).Critical == 55 && persisted.Rule(temperatures[1].Key,rule).Critical == 87, "Override did not survive or leaked across devices");
            Console.WriteLine("PASS: hardware limits, green/orange/red boundaries, low FPS, missing values and rule persistence");
        }
    }
}
