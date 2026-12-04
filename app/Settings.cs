// Core
using System;
using System.IO;
using System.Xml.Linq;

namespace Chepio.Monitor
{
    internal sealed class Settings
    {
        private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Chepio", "Monitor");
        private static readonly string FileName = Path.Combine(Folder, "settings.xml");
        internal bool Pinned = true, Compact, Fps = true;
        internal string Screen;
        internal int? Left, Top;
        internal double Width = 690, Height = 535;
        internal readonly WidgetSelection Widget = new WidgetSelection();

        internal static Settings Load()
        {
            var settings = new Settings();
            try
            {
                if (!File.Exists(FileName)) return settings;
                var root = XElement.Load(FileName);
                settings.Pinned = (bool?)root.Attribute("pinned") ?? true;
                settings.Compact = (bool?)root.Attribute("compact") ?? false;
                settings.Fps = (bool?)root.Attribute("fps") ?? true;
                settings.Screen = (string)root.Attribute("screen");
                settings.Left = (int?)root.Attribute("x");
                settings.Top = (int?)root.Attribute("y");
                settings.Width = Size((double?)root.Attribute("width"), 690, 540, 3000);
                settings.Height = Size((double?)root.Attribute("height"), 535, 435, 2000);
                settings.Widget.Read(root.Element("widget"));
            }
            catch (Exception) { return new Settings(); }
            return settings;
        }

        private static double Size(double? value, double fallback, double min, double max)
        {
            return value.HasValue && value >= min && value <= max ? value.Value : fallback;
        }

        internal void Save()
        {
            Directory.CreateDirectory(Folder);
            var root = new XElement("monitor", new XAttribute("pinned", Pinned), new XAttribute("compact", Compact),
                new XAttribute("fps", Fps), new XAttribute("width", Width), new XAttribute("height", Height));
            root.SetAttributeValue("screen", Screen);
            root.SetAttributeValue("x", Left);
            root.SetAttributeValue("y", Top);
            root.Add(Widget.Write());
            string staged = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                root.Save(staged);
                if (File.Exists(FileName)) File.Replace(staged, FileName, null);
                else File.Move(staged, FileName);
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }
    }
}
