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
        }
    }
}
