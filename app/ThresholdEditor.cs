// Core
using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Chepio.Monitor
{
    internal sealed class ThresholdEditor
    {
        private sealed class Option
        {
            internal string Key, Caption, Unit;
            internal ThresholdRule Automatic;
            public override string ToString() { return Caption; }
        }
        private readonly WidgetSelection options;
        private readonly Action changed;
        private readonly Window window;
        private Option Current { get { return (Option)Get<ComboBox>("Metric").SelectedItem; } }
        internal ThresholdEditor(WidgetSelection selection, WidgetSensors catalog, Action onChanged)
        {
            options = selection; changed = onChanged;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ThresholdEditor.xaml")) window = (Window)XamlReader.Load(stream);
            window.Icon = ApplicationIcon.WindowImage;
            var picker = Get<ComboBox>("Metric");
            foreach (var id in WidgetSelection.Summary)
                picker.Items.Add(new Option { Key = id, Caption = id == "FPS" ? "FPS" : id + " · загрузка", Unit = id == "FPS" ? "FPS" : "%", Automatic = ThresholdRule.Summary(id) });
            foreach (var sensor in catalog.Ordered.OrderByDescending(s => selection.Shows(s.Key)))
                picker.Items.Add(new Option { Key = sensor.Key, Caption = sensor.Caption + "  —  " + sensor.Device + " (" + sensor.Kind + ")", Unit = HardwareReader.Unit(sensor.Kind), Automatic = sensor.Automatic });
            picker.SelectionChanged += delegate { LoadRule(); };
            Get<ComboBox>("Direction").SelectionChanged += delegate { Explain(); };
            Get<Button>("Apply").Click += delegate { Apply(); };
            Get<Button>("Reset").Click += delegate { options.Rules.Remove(Current.Key); changed(); LoadRule(); };
            Get<Button>("Close").Click += delegate { window.Close(); };
            picker.SelectedIndex = 0;
        }
        internal void Show(Window owner) { window.Owner = owner; window.ShowDialog(); }
        private T Get<T>(string id) where T : FrameworkElement { return (T)window.FindName(id); }
        private void Explain()
        {
            Get<TextBlock>("Normal").Text = Get<ComboBox>("Direction").SelectedIndex == 1 ?
                "Зелёный — выше оранжевого порога." : "Зелёный — ниже оранжевого порога.";
        }
        private void LoadRule()
        {
            var item = Current;
            if (item == null) return;
            var rule = options.Rule(item.Key, item.Automatic);
            string unit = String.IsNullOrEmpty(item.Unit) ? "" : ", " + item.Unit;
            Get<TextBlock>("WarningLabel").Text = "Оранжевый" + unit; Get<TextBlock>("CriticalLabel").Text = "Красный" + unit;
            Get<TextBlock>("Source").Text = rule == null ? "Для этого датчика можно задать свои пороги." : rule.Source;
            Get<TextBox>("Warning").Text = rule == null ? "" : rule.Warning.ToString(CultureInfo.CurrentCulture);
            Get<TextBox>("Critical").Text = rule == null ? "" : rule.Critical.ToString(CultureInfo.CurrentCulture);
            Get<ComboBox>("Direction").SelectedIndex = rule != null && rule.Lower ? 1 : 0;
            Get<TextBlock>("Result").Text = "";
            Explain();
        }
        private static bool Parse(string text, out double value)
        {
            return Double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
        private void Apply()
        {
            bool lower = Get<ComboBox>("Direction").SelectedIndex == 1;
            double warn, crit;
            var message = Get<TextBlock>("Result");
            if (!Parse(Get<TextBox>("Warning").Text, out warn) || !Parse(Get<TextBox>("Critical").Text, out crit) || !ThresholdRule.Valid(warn,crit,lower))
            {
                message.Text = lower ? "Введите два числа. Красный порог должен быть ниже оранжевого." : "Введите два числа. Красный порог должен быть выше оранжевого."; return;
            }
            if (Current.Unit == "%" && (Math.Min(warn,crit) < 0 || Math.Max(warn,crit) > 100)) { message.Text = "Введите проценты от 0 до 100."; return; }
            if (Current.Key == "FPS" && Math.Min(warn,crit) < 0) { message.Text = "FPS должен быть не меньше нуля."; return; }
            options.Rules[Current.Key] = new ThresholdRule(warn,crit,lower,"Ваши пороги");
            changed(); LoadRule(); message.Text = "Пороги сохранены.";
        }
    }
}
