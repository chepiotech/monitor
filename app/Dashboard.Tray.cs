// Core
using System;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Chepio.Monitor
{
    internal sealed partial class Dashboard
    {
        private Forms.NotifyIcon tray;
        private Forms.ContextMenuStrip trayMenu;
        private Icon trayImage;
        private bool inTray;
        private WindowState restoreState = WindowState.Normal;

        private void CreateTray()
        {
            trayMenu = new Forms.ContextMenuStrip();
            var visibility = trayMenu.Items.Add("Скрыть в трей", null, delegate { if (window.WindowState == WindowState.Minimized) ShowFromTray(); else HideToTray(); });
            var mode = trayMenu.Items.Add("Открыть виджет", null, delegate { ShowFromTray(); ToggleCompact(); });
            trayMenu.Items.Add("Настроить виджет…", null, delegate { OpenEditor(); });
            var pin = (Forms.ToolStripMenuItem)trayMenu.Items.Add("Поверх окон", null, delegate { SetPinned(!settings.Pinned); });
            trayMenu.Items.Add(new Forms.ToolStripSeparator());
            trayMenu.Items.Add("Выход", null, delegate { window.Close(); });
            trayMenu.Opening += delegate {
                visibility.Text = window.WindowState == WindowState.Minimized ? "Показать окно" : "Скрыть в трей";
                mode.Text = settings.Compact ? "Открыть полную панель" : "Открыть виджет";
                pin.Checked = settings.Pinned;
            };
            trayImage = Icon.ExtractAssociatedIcon(typeof(Dashboard).Assembly.Location);
            tray = new Forms.NotifyIcon { Icon = trayImage ?? SystemIcons.Application, Text = "Chepio Monitor", ContextMenuStrip = trayMenu, Visible = true };
            tray.MouseDoubleClick += delegate(object sender, Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) ShowFromTray(); };
            window.StateChanged += OnTrayRestore;
        }

        private void HideToTray()
        {
            if (inTray) return;
            SaveState();
            restoreState = window.WindowState == WindowState.Maximized ? WindowState.Maximized : WindowState.Normal;
            if (editor != null) { editor.Window.Owner = null; editor.Window.ShowInTaskbar = true; }
            window.WindowState = WindowState.Minimized;
            window.ShowInTaskbar = false;
            inTray = true;
        }

        private void OnTrayRestore(object sender, EventArgs e)
        {
            if (!inTray || window.WindowState == WindowState.Minimized) return;
            inTray = false;
            window.ShowInTaskbar = true;
        }
        private void ShowFromTray()
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = inTray ? restoreState : WindowState.Normal;
            window.Activate();
        }
        private void DisposeTray()
        {
            window.StateChanged -= OnTrayRestore;
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            if (trayMenu != null) trayMenu.Dispose();
            if (trayImage != null) trayImage.Dispose();
        }
    }
}
