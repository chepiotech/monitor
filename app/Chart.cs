// Core
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Chepio.Monitor
{
    internal sealed class Chart : FrameworkElement
    {
        private readonly Queue<double> points = new Queue<double>();
        private readonly Pen stroke;
        private readonly Pen grid = new Pen(new SolidColorBrush(Color.FromRgb(51, 65, 69)), 1);
        private readonly double ceiling;
        internal Chart(Brush color, double max)
        {
            stroke = new Pen(color, 1.8) { LineJoin = PenLineJoin.Round };
            ceiling = max;
            IsHitTestVisible = false;
        }
        internal void Add(double value)
        {
            if (points.Count == 60) points.Dequeue();
            points.Enqueue(value);
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            double width = ActualWidth, height = ActualHeight - 4;
            if (width <= 0 || height < 1) return;
            dc.DrawLine(grid, new Point(0, height + 2), new Point(width, height + 2));
            dc.DrawLine(grid, new Point(0, height / 2 + 2), new Point(width, height / 2 + 2));
            double max = ceiling > 0 ? ceiling : Math.Max(30, points.DefaultIfEmpty(0).Max() * 1.1);
            int i = 60 - points.Count;
            Point? previous = null;
            foreach (double value in points)
            {
                var p = new Point(width * i++ / 59, 2 + height * (1 - Math.Min(value / max, 1)));
                if (value < 0) { previous = null; continue; }
                if (previous.HasValue) dc.DrawLine(stroke, previous.Value, p);
                else dc.DrawEllipse(stroke.Brush, null, p, 1.5, 1.5);
                previous = p;
            }
        }
    }
}
