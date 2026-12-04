// Core
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Chepio.Monitor
{
    internal sealed class WidgetSelection
    {
        internal static readonly string[] Summary = { "FPS", "CPU", "GPU", "RAM" };
        internal bool AllTemperatures { get; private set; }
        private readonly Dictionary<string, bool> overrides = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly Dictionary<string, WidgetSensor> remembered = new Dictionary<string, WidgetSensor>(StringComparer.Ordinal);
        internal IEnumerable<WidgetSensor> Remembered { get { return remembered.Values; } }
        internal bool HasTemperatureExceptions { get { return overrides.Keys.Any(WidgetSensor.IsTemperatureKey); } }

        internal WidgetSelection() { AllTemperatures = true; }
        private bool Default(string key) { return Array.IndexOf(Summary, key) >= 0 || (AllTemperatures && WidgetSensor.IsTemperatureKey(key)); }
        internal bool Shows(string key)
        {
            bool value;
            return overrides.TryGetValue(key, out value) ? value : Default(key);
        }
        internal void Set(string key, bool visible, WidgetSensor sensor)
        {
            if (visible == Default(key)) { overrides.Remove(key); remembered.Remove(key); }
            else
            {
                overrides[key] = visible;
                if (sensor != null) remembered[key] = sensor;
            }
        }
        internal void SetTemperatures(bool visible)
        {
            AllTemperatures = visible;
            foreach (var key in overrides.Keys.Where(WidgetSensor.IsTemperatureKey).ToArray())
            {
                overrides.Remove(key); remembered.Remove(key);
            }
        }
        internal void Read(XElement node)
        {
            if (node == null) return;
            bool enabled;
            if (Boolean.TryParse((string)node.Attribute("temperatures"), out enabled)) AllTemperatures = enabled;
            foreach (var item in node.Elements("item"))
            {
                string key = (string)item.Attribute("id");
                if (String.IsNullOrEmpty(key) || !Boolean.TryParse((string)item.Attribute("show"), out enabled)) continue;
                if (Array.IndexOf(Summary, key) >= 0) { Set(key, enabled, null); continue; }
                if (!WidgetSensor.IsTemperatureKey(key) && !key.StartsWith("s:", StringComparison.Ordinal)) continue;
                var sensor = new WidgetSensor { Key = key, Group = (string)item.Attribute("group") ?? key, Device = (string)item.Attribute("device") ?? "",
                    ShortDevice = (string)item.Attribute("short") ?? "", Name = (string)item.Attribute("name") ?? key, Kind = (string)item.Attribute("kind") ?? "" };
                Set(key, enabled, sensor);
            }
        }
        internal XElement Write()
        {
            var root = new XElement("widget", new XAttribute("temperatures", AllTemperatures));
            foreach (var entry in overrides.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var item = new XElement("item", new XAttribute("id", entry.Key), new XAttribute("show", entry.Value));
                WidgetSensor s;
                if (remembered.TryGetValue(entry.Key, out s))
                {
                    item.SetAttributeValue("group", s.Group); item.SetAttributeValue("device", s.Device);
                    item.SetAttributeValue("short", s.ShortDevice); item.SetAttributeValue("name", s.Name); item.SetAttributeValue("kind", s.Kind);
                }
                root.Add(item);
            }
            return root;
        }
    }
}
