// Core
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace Chepio.Monitor
{
    internal sealed class WidgetEditor
    {
        internal readonly Window Window;
        private readonly WidgetSelection options;
        private readonly WidgetSensors sensors;
        private readonly Action changed;
        private readonly Dictionary<WidgetSensor, TextBlock> values = new Dictionary<WidgetSensor, TextBlock>();
        private readonly Dictionary<string, CheckBox> checks = new Dictionary<string, CheckBox>();
        private int revision = -1;
        private bool hasSample, synchronizing;
        private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(178,194,201));
        private static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(161,227,192));

        internal WidgetEditor(WidgetSelection selection, WidgetSensors catalog, Action onChanged)
        {
            options = selection; sensors = catalog; changed = onChanged;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WidgetEditor.xaml")) Window = (Window)XamlReader.Load(stream);
            Window.Icon = ApplicationIcon.WindowImage;
            foreach (string id in WidgetSelection.Summary) Get<UniformGrid>("Summary").Children.Add(Choice(id, id, null));
            var all = Get<CheckBox>("AllTemperatures");
            RoutedEventHandler bulk = delegate {
                if (synchronizing) return;
                options.SetTemperatures(options.HasTemperatureExceptions || all.IsChecked == true);
                synchronizing = true;
                try { foreach (var check in checks) check.Value.IsChecked = options.Shows(check.Key); }
                finally { synchronizing = false; }
                Apply();
            };
            all.Checked += bulk; all.Unchecked += bulk;
            var other = Get<CheckBox>("OtherSensors");
            other.Checked += delegate { ShowRows(true); }; other.Unchecked += delegate { ShowRows(true); };
            Get<TextBox>("Search").TextChanged += delegate { ShowRows(true); };
            Get<Button>("Done").Click += delegate { Window.Close(); };
            Get<Button>("Thresholds").Click += delegate { new ThresholdEditor(options, sensors, changed).Show(Window); };
            Refresh();
        }
        private T Get<T>(string id) where T : FrameworkElement { return (T)Window.FindName(id); }
        private CheckBox Choice(string key, string label, WidgetSensor sensor)
        {
            var check = new CheckBox { Content = label, IsChecked = options.Shows(key), Margin = new Thickness(0,2,4,2) };
            AutomationProperties.SetAutomationId(check, "Select:" + key);
            if (sensor != null) { check.ToolTip = sensor.Description; checks[key] = check; }
            RoutedEventHandler update = delegate {
                if (synchronizing) return;
                options.Set(key, check.IsChecked == true, sensor); Apply();
            };
            check.Checked += update; check.Unchecked += update;
            return check;
        }
        private void Apply() { UpdateCount(); changed(); }
        private void UpdateCount()
        {
            synchronizing = true;
            try { Get<CheckBox>("AllTemperatures").IsChecked = options.HasTemperatureExceptions ? (bool?)null : options.AllTemperatures; }
            finally { synchronizing = false; }
            Get<TextBlock>("Count").Text = "Показателей на виджете: " + (WidgetSelection.Summary.Count(options.Shows) + sensors.Ordered.Count(s => options.Shows(s.Key)));
        }
        internal void Refresh()
        {
            if (revision != sensors.Revision || hasSample != sensors.HasSample) ShowRows(false);
            foreach (var entry in values)
            {
                var sensor = entry.Key;
                entry.Value.Text = sensors.Value(sensor);
                ReadingColor.Apply(entry.Value, sensors.Number(sensor), options.Rule(sensor.Key, sensor.Automatic), sensor.Description);
            }
        }
        private void ShowRows(bool scrollToTop)
        {
            revision = sensors.Revision; hasSample = sensors.HasSample;
            var body = Get<StackPanel>("Channels"); body.Children.Clear(); checks.Clear(); values.Clear();
            string query = Get<TextBox>("Search").Text.Trim();
            bool others = Get<CheckBox>("OtherSensors").IsChecked == true;
            var visible = sensors.Ordered.Where(s => (others || s.Temperature || options.Shows(s.Key)) &&
                (s.Description + " " + s.Caption).IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0);
            foreach (var group in visible.GroupBy(s => s.Group))
            {
                var first = group.First();
                body.Children.Add(new TextBlock { Text = first.ShortDevice + " · " + first.Device, FontSize = 13, FontWeight = FontWeights.SemiBold,
                    Foreground = Accent, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,9,0,3) });
                foreach (var sensor in group)
                {
                    var row = new DockPanel { Margin = new Thickness(4,1,5,1) };
                    var reading = new TextBlock { Foreground = Muted, Text = sensors.Value(sensor), Margin = new Thickness(6,1,0,0) };
                    DockPanel.SetDock(reading, Dock.Right); row.Children.Add(reading); values.Add(sensor, reading);
                    var check = Choice(sensor.Key, sensor.Name, sensor);
                    check.Content = new TextBlock { Text = sensor.Name, TextTrimming = TextTrimming.CharacterEllipsis };
                    AutomationProperties.SetName(check, sensor.Name + " · " + sensor.Device + " (" + sensor.Kind + ")");
                    row.Children.Add(check); body.Children.Add(row);
                }
            }
            if (values.Count == 0) body.Children.Add(new TextBlock { Foreground = Muted, TextWrapping = TextWrapping.Wrap,
                Text = query.Length != 0 ? "Совпадений нет." : hasSample ? "Нет подходящих датчиков. Включите «Другие датчики» для просмотра остальных показаний." : "Ожидание данных датчиков…" });
            if (scrollToTop) Get<ScrollViewer>("Scroller").ScrollToTop();
            UpdateCount();
        }
    }
}
