// Core
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Chepio.Monitor
{
    internal sealed class TargetWindow
    {
        internal uint Pid;
        internal string Title;
    }

    internal static class Desktop
    {
        internal const uint UnknownSource = UInt32.MaxValue;
        private static readonly uint OwnPid = (uint)Process.GetCurrentProcess().Id;
        private delegate bool Visitor(IntPtr window, IntPtr data);
        [DllImport("user32")] private static extern bool EnumWindows(Visitor visitor, IntPtr data);
        [DllImport("user32")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int length);
        [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder text, int length);
        [DllImport("user32")] private static extern IntPtr GetWindowLongPtrW(IntPtr hwnd, int index);
        [DllImport("dwmapi")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int size);
        [DllImport("dwmapi")] internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("gdi32")] private static extern int D3DKMTOpenAdapterFromGdiDisplayName(ref Adapter adapter);
        [DllImport("gdi32")] private static extern int D3DKMTCloseAdapter(ref uint adapter);

        [StructLayout(LayoutKind.Sequential)] internal struct Rect { internal int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Adapter
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            public uint Handle, LuidLow;
            public int LuidHigh;
            public uint Source;
        }

        internal static uint PrimarySource()
        {
            var adapter = new Adapter { Name = Screen.PrimaryScreen.DeviceName };
            if (D3DKMTOpenAdapterFromGdiDisplayName(ref adapter) != 0) return UnknownSource;
            D3DKMTCloseAdapter(ref adapter.Handle);
            return adapter.Source;
        }

        internal static List<TargetWindow> Candidates()
        {
            var result = new List<TargetWindow>();
            var seen = new HashSet<uint>();
            EnumWindows(delegate(IntPtr hwnd, IntPtr unused) {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == OwnPid || seen.Contains(pid) || !IsWindowVisible(hwnd) || IsIconic(hwnd) ||
                    (GetWindowLongPtrW(hwnd, -20).ToInt64() & 0x80) != 0 || !Screen.FromHandle(hwnd).Primary) return true;
                int cloaked;
                if (DwmGetWindowAttribute(hwnd, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                var name = new StringBuilder(160);
                GetClassName(hwnd, name, name.Capacity);
                string cls = name.ToString();
                if (cls == "Progman" || cls == "WorkerW" || cls.Contains("TrayWnd")) return true;
                var title = new StringBuilder(240);
                if (GetWindowText(hwnd, title, title.Capacity) == 0) return true;
                seen.Add(pid);
                result.Add(new TargetWindow { Pid = pid, Title = title.ToString() });
                return true;
            }, IntPtr.Zero);
            return result;
        }

        internal static Screen InitialScreen(string name)
        {
            var screens = Screen.AllScreens;
            var saved = screens.FirstOrDefault(s => s.DeviceName == name);
            if (saved != null) return saved;
            if (!String.IsNullOrEmpty(name)) return Screen.PrimaryScreen;
            return screens.OrderBy(s => s.WorkingArea.Top).ThenByDescending(s => s.Primary).First();
        }

        internal static void Place(IntPtr hwnd, Screen screen, int? savedX, int? savedY)
        {
            Rect rect;
            if (!GetWindowRect(hwnd, out rect)) return;
            var area = screen.WorkingArea;
            int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
            int x = Math.Max(area.Left, Math.Min(savedX ?? area.Right - width - 18, area.Right - width));
            int y = Math.Max(area.Top, Math.Min(savedY ?? area.Top + 18, area.Bottom - height));
            SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, 0x15); // NOSIZE | NOZORDER | NOACTIVATE
        }
    }
}
