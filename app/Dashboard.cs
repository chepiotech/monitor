// Core
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Screen = System.Windows.Forms.Screen;

namespace Chepio.Monitor
{
    internal sealed partial class Dashboard
    {
        private readonly Settings settings;
        private readonly WidgetSensors sensors;
        private readonly Dictionary<WidgetSensor, TextBlock> sensorValues = new Dictionary<WidgetSensor, TextBlock>();
        private WidgetEditor editor;
        private int sensorRevision;
        private double widgetWidth, widgetHeight;
        private Sampling sampling;
        private readonly Window window;
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Dictionary<string, TextBlock> values = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> subtitles = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> compactValues = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> compactDetails = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Chart> charts = new Dictionary<string, Chart>();
        private readonly Chart fpsChart;
        private HardwareSnapshot current;
        private string deviceSignature;
        private Point? widgetDragOrigin;
        private bool details, updatingPicker;
        private IntPtr hwnd;
        private readonly bool remember;
        private static readonly Brush Accent = ColorBrush("#A1E3C0"), Muted = ColorBrush("#A8B4BA");
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

        internal Dashboard(Settings options, bool saveSettings)
        {
            settings = options;
            sensors = new WidgetSensors(options.Widget);
            remember = saveSettings;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Dashboard.xaml"))
                window = (Window)XamlReader.Load(stream);
            window.Icon = ApplicationIcon.WindowImage;
            Get<Image>("BrandImage").Source = ApplicationIcon.HeaderImage;
            fpsChart = new Chart(Accent, 0);
            Get<Grid>("FpsGraph").Children.Add(fpsChart);
            AddCard("CPU", "Процессор", "#93CAED");
            AddCard("GPU", "Графика", "#B6A4E8");
            AddCard("RAM", "Память", "#E6BD83");
            foreach (string key in WidgetSelection.Summary) AddCompact(key);
            RebuildWidget();
            Get<Button>("ChooseReadings").Click += delegate { OpenEditor(); };
            Get<Button>("Pin").Click += delegate { SetPinned(!settings.Pinned); };
            Get<Button>("Compact").Click += delegate { ToggleCompact(); };
            Get<Button>("MenuButton").Click += delegate { OpenMenu(false); };
            Get<Button>("WidgetMenu").Click += delegate { OpenMenu(false); };
            Get<Border>("Widget").MouseRightButtonUp += delegate(object sender, MouseButtonEventArgs e) { OpenMenu(true); e.Handled = true; };
            var widgetMetrics = Get<Grid>("WidgetBody");
            widgetMetrics.MouseLeftButtonDown += StartWidgetGesture;
            widgetMetrics.MouseMove += DragWidget;
            Get<Button>("FpsAccess").Click += delegate { Elevate(); };
            Get<Button>("OverviewButton").Click += delegate { SelectView(false); };
            Get<Button>("DevicesButton").Click += delegate { SelectView(true); };
            Get<ComboBox>("DevicePicker").SelectionChanged += delegate { if (!updatingPicker) UpdateRows(); };
            window.PreviewKeyDown += OnKey;
            window.SourceInitialized += OnSource;
            window.ContentRendered += OnShown;
            window.Closing += OnClosing;
            window.Closed += delegate { SystemEvents.DisplaySettingsChanged -= OnDisplayChanged; };
            ApplyMode();
            SetPinned(settings.Pinned);
            SelectView(false);
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += delegate { Tick(); };
        }

        internal Window Window { get { return window; } }
        private T Get<T>(string name) where T : FrameworkElement { return (T)window.FindName(name); }
        private static Brush ColorBrush(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        private static string Number(double? value) { return value.HasValue && value >= 0 ? value.Value.ToString("0", Russian) : "—"; }
        private static string Percent(double? value) { return value.HasValue && value >= 0 ? Number(value) + "%" : "—"; }

        private void AddCard(string key, string label, string color)
        {
            var grid = new Grid();
            foreach (var size in new[] { GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto })
                grid.RowDefinitions.Add(new RowDefinition { Height = size });
            var title = new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeights.SemiBold };
            var value = new TextBlock { Text = "—", FontSize = 32, FontWeight = FontWeights.SemiBold };
            var chart = new Chart(ColorBrush(color), 100) { MaxHeight = 45, Margin = new Thickness(0, 0, 0, 3) };
            var sub = new TextBlock { Text = "Чтение…", Style = (Style)window.Resources["Caption"] };
            AutomationProperties.SetName(value, key);
            grid.Children.Add(title);
            grid.Children.Add(value); Grid.SetRow(value, 1);
            grid.Children.Add(chart); Grid.SetRow(chart, 2);
            grid.Children.Add(sub); Grid.SetRow(sub, 3);
            var card = new Border { Style = (Style)window.Resources["Card"], Margin = new Thickness(4, 0, 4, 0), Child = grid };
            Get<UniformGrid>("Metrics").Children.Add(card);
            values[key] = value; subtitles[key] = sub; charts[key] = chart;
        }

        private void AddCompact(string key)
        {
            var box = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            box.Children.Add(new TextBlock { Text = key, FontSize = 10, Foreground = Muted });
            var value = new TextBlock { Text = "—", FontWeight = FontWeights.SemiBold, FontSize = 14, Foreground = key == "FPS" ? Accent : window.Foreground };
            AutomationProperties.SetAutomationId(value, "Widget" + key + "Value");
            box.Children.Add(value);
            var detail = new TextBlock { Text = key == "FPS" ? "осн. экран" : "—", Foreground = Muted, FontSize = 10 };
            AutomationProperties.SetAutomationId(detail, "Widget" + key + "Detail");
            box.Children.Add(detail);
            compactDetails[key] = detail;
            compactValues[key] = value;
            var cell = new Border { Child = box, Padding = new Thickness(6, 0, 0, 0), Margin = new Thickness(0, 1, 0, 1),
                BorderBrush = (Brush)window.Resources["WidgetDivider"], BorderThickness = new Thickness(key == "FPS" ? 0 : 1, 0, 0, 0) };
            Get<UniformGrid>("CompactMetrics").Children.Add(cell);
        }

        private void OnSource(object sender, EventArgs e)
        {
            hwnd = new WindowInteropHelper(window).Handle;
            int enabled = 1;
            Desktop.DwmSetWindowAttribute(hwnd, 20, ref enabled, 4);
            var screen = Desktop.InitialScreen(settings.Screen);
            bool same = screen.DeviceName == settings.Screen;
            Desktop.Place(hwnd, screen, same ? settings.Left : null, same ? settings.Top : null);
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        }

        private void RebuildWidget()
        {
            var summary = Get<UniformGrid>("CompactMetrics");
            int basicCount = 0;
            for (int i = 0; i < WidgetSelection.Summary.Length; i++)
            {
                bool selected = settings.Widget.Shows(WidgetSelection.Summary[i]);
                summary.Children[i].Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
                if (selected) basicCount++;
            }
            summary.Columns = Math.Max(1, basicCount);
            summary.Visibility = basicCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            var rows = Get<UniformGrid>("SensorRows");
            rows.Children.Clear(); sensorValues.Clear();
            foreach (var sensor in sensors.Ordered.Where(s => settings.Widget.Shows(s.Key)))
            {
                var row = new DockPanel { Height = 18, Margin = new Thickness(3, 0, 4, 0), ToolTip = sensor.Description };
                var value = new TextBlock { Text = sensors.Value(sensor), FontSize = 11, FontWeight = FontWeights.SemiBold,
                    Foreground = sensor.Temperature ? Accent : window.Foreground, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3,0,0,0) };
                AutomationProperties.SetAutomationId(value, "WidgetSensor:" + sensor.Key);
                AutomationProperties.SetHelpText(value, sensor.Description);
                DockPanel.SetDock(value, Dock.Right); row.Children.Add(value);
                row.Children.Add(new TextBlock { Text = sensor.Caption, FontSize = 10, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                rows.Children.Add(row); sensorValues.Add(sensor, value);
            }
            int count = sensorValues.Count;
            RefreshSensorRows();
            rows.Columns = count > 1 ? 2 : 1;
            int rowCount = (count + rows.Columns - 1) / rows.Columns;
            Get<ScrollViewer>("SensorScroll").Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            bool empty = count == 0 && basicCount == 0;
            Get<Button>("ChooseReadings").Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            widgetWidth = empty ? 168 : Math.Max(26 + Math.Ceiling(58.5 * basicCount), count > 1 ? 356 : count == 1 ? 200 : 0);
            widgetHeight = empty ? 34 : Math.Max(28, 2 + (basicCount > 0 ? 50 : 0) + (count > 0 ? 3 + 18 * Math.Min(rowCount, 10) : 0));
            if (settings.Compact && hwnd != IntPtr.Zero)
            {
                window.Width = widgetWidth; window.Height = widgetHeight;
                window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(KeepOnScreen));
            }
        }

        private void OpenEditor()
        {
            if (editor != null) { editor.Window.Activate(); return; }
            editor = new WidgetEditor(settings.Widget, sensors, delegate { RebuildWidget(); SaveState(); });
            if (window.WindowState != WindowState.Minimized) editor.Window.Owner = window;
            else { editor.Window.ShowInTaskbar = true; editor.Window.WindowStartupLocation = WindowStartupLocation.CenterScreen; }
            editor.Window.Closed += delegate { editor = null; };
            editor.Window.Show();
        }

        private void OnShown(object sender, EventArgs e)
        {
            window.ContentRendered -= OnShown;
            CreateTray();
            sampling = new Sampling(settings.Fps);
            Tick();
            timer.Start();
        }

        private void OnDisplayChanged(object sender, EventArgs e)
        {
            window.Dispatcher.BeginInvoke(new Action(KeepOnScreen));
        }

        private void KeepOnScreen()
        {
            if (!window.IsVisible) return;
            Desktop.Rect r;
            if (Desktop.GetWindowRect(hwnd, out r)) Desktop.Place(hwnd, Screen.FromHandle(hwnd), r.Left, r.Top);
        }

        private void SetPinned(bool pinned)
        {
            settings.Pinned = window.Topmost = pinned;
            Get<Button>("Pin").BorderBrush = pinned ? Accent : ColorBrush("#39434A");
            Get<Button>("Pin").Foreground = pinned ? Accent : window.Foreground;
            AutomationProperties.SetHelpText(Get<Button>("Pin"), pinned ? "Включено" : "Выключено");
            SaveState();
        }

        private void ApplyMode()
        {
            bool small = settings.Compact;
            window.WindowStyle = small ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            window.ResizeMode = small ? ResizeMode.NoResize : ResizeMode.CanResize;
            window.MinWidth = small ? 80 : 540;
            window.MinHeight = small ? 28 : 435;
            window.Width = small ? widgetWidth : settings.Width;
            window.Height = small ? widgetHeight : settings.Height;
            Get<DockPanel>("Shell").Margin = small ? new Thickness(0) : new Thickness(18, 12, 18, 12);
            var controls = small ? Visibility.Collapsed : Visibility.Visible;
            Get<DockPanel>("Header").Visibility = controls;
            Get<StackPanel>("Navigation").Visibility = controls;
            Get<TextBlock>("Status").Visibility = controls;
            Get<Border>("Widget").Visibility = small ? Visibility.Visible : Visibility.Collapsed;
            UpdateVisibility();
        }

        private void ToggleCompact()
        {
            if (!settings.Compact && window.WindowState == WindowState.Normal) { settings.Width = window.ActualWidth; settings.Height = window.ActualHeight; }
            if (window.WindowState != WindowState.Normal) window.WindowState = WindowState.Normal;
            settings.Compact = !settings.Compact;
            widgetDragOrigin = null;
            ApplyMode();
            window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate {
                KeepOnScreen();
                Get<Button>(settings.Compact ? "WidgetMenu" : "Compact").Focus();
                SaveState();
            }));
        }

        private void StartWidgetGesture(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) { ToggleCompact(); e.Handled = true; }
            else widgetDragOrigin = e.GetPosition((IInputElement)sender);
        }

        private void DragWidget(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) { widgetDragOrigin = null; return; }
            if (!widgetDragOrigin.HasValue) return;
            var delta = e.GetPosition((IInputElement)sender) - widgetDragOrigin.Value;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            widgetDragOrigin = null;
            window.DragMove();
            SaveState();
        }

        private void SelectView(bool showDevices)
        {
            details = showDevices;
            Get<Button>("OverviewButton").BorderBrush = !details ? Accent : ColorBrush("#39434A");
            Get<Button>("DevicesButton").BorderBrush = details ? Accent : ColorBrush("#39434A");
            UpdateVisibility();
            if (details) UpdateDevices();
        }

        private void UpdateVisibility()
        {
            Get<Grid>("Overview").Visibility = !settings.Compact && !details ? Visibility.Visible : Visibility.Collapsed;
            Get<DockPanel>("Details").Visibility = !settings.Compact && details ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Tick()
        {
            SystemSample sys;
            Native.monitor_system(out sys);
            var frames = sampling.Frames;
            var snapshot = sampling.Hardware;
            current = snapshot != null && (DateTime.UtcNow - snapshot.TimeUtc).TotalSeconds < 8 ? snapshot : null;
            sensors.Update(current);
            if (sensorRevision != sensors.Revision) { sensorRevision = sensors.Revision; RebuildWidget(); }
            else RefreshSensorRows();
            if (editor != null) editor.Refresh();
            var cpu = current == null ? null : current.Cpu;
            var gpu = current == null ? null : current.Gpu;
            SetMetric("CPU", sys.CpuPercent, Thermal(cpu, cpu == null ? null : cpu.CpuTemp));
            SetMetric("GPU", gpu == null ? null : gpu.GpuLoad, Thermal(gpu, gpu == null ? null : gpu.GpuTemp));
            double usedGiB = (sys.TotalBytes - sys.AvailableBytes) / 1073741824.0;
            string memory = sys.TotalBytes == 0 ? "Нет данных" : String.Format(Russian, "{0:0.0} / {1:0.#} ГиБ", usedGiB, sys.TotalBytes / 1073741824.0);
            SetMetric("RAM", sys.MemoryPercent, memory);
            compactDetails["CPU"].Text = cpu != null && cpu.CpuTemp.HasValue ? Number(cpu.CpuTemp) + " °C" : "°C —";
            compactDetails["GPU"].Text = gpu != null && gpu.GpuTemp.HasValue ? Number(gpu.GpuTemp) + " °C" : "°C —";
            ColorTemperature("CPU", cpu == null ? null : cpu.CpuThermometer);
            ColorTemperature("GPU", gpu == null ? null : gpu.GpuThermometer);
            compactDetails["RAM"].Text = sys.TotalBytes == 0 ? "—" : usedGiB >= 1024
                ? (usedGiB / 1024).ToString("0.#", Russian) + " ТиБ"
                : usedGiB.ToString(usedGiB < 100 ? "0.#" : "0", Russian) + " ГиБ";
            compactDetails["FPS"].ToolTip = frames.Source;
            ReadingColor.Apply(compactDetails["RAM"], sys.TotalBytes > 0 ? (double?)sys.MemoryPercent : null, settings.Widget.Rule("RAM", ThresholdRule.Summary("RAM")), memory);
            var fpsRule = settings.Widget.Rule("FPS", ThresholdRule.Summary("FPS"));
            double? rate = frames.Rate < 0 ? (double?)null : frames.Rate;
            ReadingColor.Apply(compactValues["FPS"], rate, fpsRule, frames.Source);
            ReadingColor.Apply(Get<TextBlock>("FpsValue"), rate, fpsRule, frames.Source);
            Get<TextBlock>("FpsValue").Text = compactValues["FPS"].Text = Number(frames.Rate);
            Get<TextBlock>("FpsSource").Text = frames.Source;
            Get<TextBlock>("FpsSource").ToolTip = frames.Source;
            Get<Button>("FpsAccess").Visibility = frames.State == 2 && !Program.IsElevated() ? Visibility.Visible : Visibility.Collapsed;
            fpsChart.Add(frames.Rate);
            var status = Get<TextBlock>("Status");
            status.Text = current == null
                ? (sampling.HardwareError == null ? "Ожидание свежих данных датчиков…" : "Датчики недоступны · идёт повторная попытка")
                : String.Format("Обновлено в {0:HH:mm:ss}   ·   Устройств {1}", current.TimeUtc.ToLocalTime(), current.Devices.Count);
            status.ToolTip = sampling.HardwareError ?? (current == null ? null : String.Join("\n", current.Errors));
            if (details && !settings.Compact) UpdateDevices();
        }

        private static string Thermal(Device device, double? temperature)
        {
            if (device == null) return "Ожидание датчика";
            return (temperature.HasValue ? temperature.Value.ToString("0", Russian) + " °C" : "Температура —") + "  ·  " + device.Name;
        }

        private void SetMetric(string key, double? value, string sub)
        {
            compactValues[key].Text = values[key].Text = Percent(value);
            subtitles[key].Text = sub;
            subtitles[key].ToolTip = sub;
            var rule = settings.Widget.Rule(key, ThresholdRule.Summary(key));
            double? sample = value >= 0 ? value : null;
            ReadingColor.Apply(compactValues[key], sample, rule, sub);
            ReadingColor.Apply(values[key], sample, rule, sub);
            charts[key].Add(value ?? -1);
        }

        private void ColorTemperature(string key, Reading reading)
        {
            var sensor = sensors.Thermometer(reading);
            ReadingColor.Apply(compactDetails[key], reading == null ? null : reading.Value, sensor == null ? null : settings.Widget.Rule(sensor.Key, sensor.Automatic),
                sensor == null ? null : sensor.Description);
        }

        private void RefreshSensorRows()
        {
            foreach (var row in sensorValues)
            {
                var s = row.Key;
                row.Value.Text = sensors.Value(s);
                ReadingColor.Apply(row.Value, sensors.Number(s), settings.Widget.Rule(s.Key, s.Automatic), s.Description);
            }
        }

        private void UpdateDevices()
        {
            var picker = Get<ComboBox>("DevicePicker");
            var devices = current == null ? new List<Device>() : current.Devices;
            string signature = String.Join("\n", devices.Select(d => d.Id + d.Name));
            if (signature != deviceSignature)
            {
                var previous = picker.SelectedItem as Device;
                updatingPicker = true;
                picker.ItemsSource = devices;
                picker.SelectedItem = devices.FirstOrDefault(d => previous != null && d.Id == previous.Id) ?? devices.FirstOrDefault();
                updatingPicker = false;
                deviceSignature = signature;
            }
            UpdateRows();
        }

        private void UpdateRows()
        {
            var selected = Get<ComboBox>("DevicePicker").SelectedItem as Device;
            var device = current == null || selected == null ? null : current.Devices.FirstOrDefault(d => d.Id == selected.Id);
            Get<ItemsControl>("Rows").ItemsSource = device != null && device.Readings.Count > 0 ? device.Readings :
                new List<Reading> { new Reading { Name = device == null ? "Ожидание устройств…" : "Устройство не передаёт показания", Text = "—" } };
        }

        private static MenuItem ActionItem(string title, Action run)
        {
            var item = new MenuItem { Header = title };
            item.Click += delegate { run(); };
            return item;
        }

        private void OpenMenu(bool atPointer)
        {
            if (sampling == null) return;
            var menu = new ContextMenu { PlacementTarget = Get<Button>(settings.Compact ? "WidgetMenu" : "MenuButton"),
                Placement = atPointer ? PlacementMode.MousePoint : PlacementMode.Bottom };
            var customize = ActionItem("Настроить виджет…", OpenEditor);
            AutomationProperties.SetAutomationId(customize, "CustomizeWidget"); menu.Items.Add(customize);
            if (settings.Compact)
            {
                var expand = ActionItem("Развернуть панель", ToggleCompact);
                expand.InputGestureText = "Ctrl+M";
                AutomationProperties.SetAutomationId(expand, "WidgetExpand");
                menu.Items.Add(expand);
                var pin = ActionItem("Поверх окон", delegate { SetPinned(!settings.Pinned); });
                pin.InputGestureText = "Ctrl+T";
                pin.IsChecked = settings.Pinned;
                menu.Items.Add(pin);
                menu.Items.Add(new Separator());
            }
            var displays = new MenuItem { Header = "Разместить панель на экране" };
            foreach (var screen in Screen.AllScreens)
            {
                var s = screen;
                var item = ActionItem(s.DeviceName.Replace(@"\\.\DISPLAY", "Экран ") + (s.Primary ? " · основной" : "") +
                    String.Format("   {0} × {1}", s.Bounds.Width, s.Bounds.Height), delegate { Desktop.Place(hwnd, s, null, null); SaveState(); });
                item.IsChecked = s.DeviceName == Screen.FromHandle(hwnd).DeviceName;
                displays.Items.Add(item);
            }
            menu.Items.Add(displays);
            var automaticStart = ActionItem("Запускать при входе в Windows", delegate {
                try { Startup.Toggle(); }
                catch (Exception ex) { MessageBox.Show(window, ex.GetBaseException().Message, "Автозапуск Chepio Monitor"); }
            });
            automaticStart.IsEnabled = Startup.Installed;
            if (automaticStart.IsEnabled)
            {
                try { automaticStart.IsChecked = Startup.Enabled; }
                catch (Exception ex) { automaticStart.ToolTip = ex.GetBaseException().Message; }
            }
            else automaticStart.ToolTip = "Доступно в установленной версии";
            menu.Items.Add(automaticStart);
            var fps = ActionItem("Измерять FPS", delegate { settings.Fps = !settings.Fps; sampling.RefreshCapture(settings.Fps); });
            fps.IsChecked = settings.Fps; menu.Items.Add(fps);
            var sources = new MenuItem { Header = "Источник FPS на основном экране", IsEnabled = settings.Fps };
            var automatic = ActionItem("Автоматически", delegate { sampling.SelectedPid = 0; });
            automatic.IsChecked = sampling.SelectedPid == 0; sources.Items.Add(automatic);
            foreach (var candidate in Desktop.Candidates())
            {
                var c = candidate;
                var item = ActionItem(c.Title.Length > 60 ? c.Title.Substring(0, 60) + "…" : c.Title, delegate { sampling.SelectedPid = c.Pid; });
                item.IsChecked = sampling.SelectedPid == c.Pid; sources.Items.Add(item);
            }
            menu.Items.Add(sources);
            if (settings.Fps && sampling.Frames.State != 1) menu.Items.Add(ActionItem("Повторить захват FPS", delegate { sampling.RefreshCapture(true); }));
            menu.Items.Add(new Separator());
            menu.Items.Add(ActionItem("Драйвер температур PawnIO…", delegate { Process.Start("https://pawnio.eu/"); }));
            if (!Program.IsElevated()) menu.Items.Add(ActionItem("Запустить с правами администратора…", Elevate));
            menu.Items.Add(new Separator());
            menu.Items.Add(ActionItem("Скрыть в трей", HideToTray));
            menu.Items.Add(ActionItem("Выйти из программы", window.Close));
            menu.IsOpen = true;
        }

        private void Elevate()
        {
            try
            {
                var me = Process.GetCurrentProcess();
                Process.Start(new ProcessStartInfo(me.MainModule.FileName, "--replace " + me.Id) { UseShellExecute = true, Verb = "runas" });
                window.Close();
            }
            catch (Win32Exception ex) { if (ex.NativeErrorCode != 1223) MessageBox.Show(window, ex.Message, "Chepio Monitor"); }
        }

        private void OnKey(object sender, KeyEventArgs e)
        {
            if (settings.Compact && (e.Key == Key.Apps || (e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift)))
            {
                OpenMenu(false); e.Handled = true; return;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.T) SetPinned(!settings.Pinned);
            else if (e.Key == Key.M) ToggleCompact();
            else return;
            e.Handled = true;
        }

        private void SaveState()
        {
            if (!remember || hwnd == IntPtr.Zero) return;
            Desktop.Rect rect;
            if (window.WindowState == WindowState.Normal && Desktop.GetWindowRect(hwnd, out rect))
            {
                settings.Left = rect.Left; settings.Top = rect.Top; settings.Screen = Screen.FromHandle(hwnd).DeviceName;
                if (!settings.Compact) { settings.Width = window.ActualWidth; settings.Height = window.ActualHeight; }
            }
            try { settings.Save(); } catch (Exception ex) { Trace.TraceWarning(ex.Message); }
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            timer.Stop();
            DisposeTray();
            SaveState();
            if (sampling != null) sampling.Dispose();
        }
    }
}
