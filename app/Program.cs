// Core
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows;

namespace Chepio.Monitor
{
    internal static class Program
    {
        [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string name);
        [DllImport("user32")] private static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32")] private static extern bool ShowWindow(IntPtr hwnd, int how);

        internal static bool IsElevated()
        {
            using (var identity = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--diagnostics") return Diagnostics.Write(args[1]);
            int previous;
            if (args.Length == 2 && args[0] == "--replace" && Int32.TryParse(args[1], out previous))
            {
                try { using (var old = Process.GetProcessById(previous)) old.WaitForExit(6000); }
                catch (ArgumentException) { }
            }
            using (var instance = new Mutex(false, @"Local\ChepioMonitor.Dashboard"))
            {
                bool acquired;
                try { acquired = instance.WaitOne(0); } catch (AbandonedMutexException) { acquired = true; }
                if (!acquired)
                {
                    var hwnd = FindWindow(null, "Chepio Monitor");
                    if (hwnd != IntPtr.Zero) { if (IsIconic(hwnd)) ShowWindow(hwnd, 9); SetForegroundWindow(hwnd); }
                    return 0;
                }
                try
                {
                    var app = new Application();
                    var dashboard = new Dashboard(Settings.Load(), true);
                    return app.Run(dashboard.Window);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось открыть приложение.\n" + ex.GetBaseException().Message, "Chepio Monitor", MessageBoxButton.OK, MessageBoxImage.Error);
                    return 1;
                }
                finally { instance.ReleaseMutex(); }
            }
        }
    }
}
