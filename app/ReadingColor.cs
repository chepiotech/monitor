// Core
using System;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Chepio.Monitor
{
    internal static class ReadingColor
    {
        private static readonly Brush[] Brushes = {
            new SolidColorBrush(Color.FromRgb(157,171,178)), new SolidColorBrush(Color.FromRgb(237,242,244)),
            new SolidColorBrush(Color.FromRgb(133,225,164)), new SolidColorBrush(Color.FromRgb(255,179,93)), new SolidColorBrush(Color.FromRgb(255,125,124)) };
        private static readonly string[] Names = { "Нет данных", "Без порогов", "Норма", "Предупреждение", "Критично" };
        internal static void Apply(TextBlock target, double? sample, ThresholdRule rule, string help)
        {
            int state = (int)ThresholdRule.Classify(sample, rule);
            target.Foreground = Brushes[state];
            AutomationProperties.SetItemStatus(target, Names[state]);
            AutomationProperties.SetHelpText(target, help ?? Names[state]);
            target.ToolTip = String.IsNullOrEmpty(help) ? Names[state] : help + " · " + Names[state];
        }
    }
}
