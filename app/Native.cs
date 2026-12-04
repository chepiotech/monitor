// Core
using System.Runtime.InteropServices;

namespace Chepio.Monitor
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct SystemSample
    {
        internal double CpuPercent;
        internal ulong TotalBytes;
        internal ulong AvailableBytes;
        internal double MemoryPercent { get { return TotalBytes == 0 ? -1 : 100.0 * (TotalBytes - AvailableBytes) / TotalBytes; } }
    }

    internal static class Native
    {
        private const string Core = "monitor_core.dll";
        [DllImport(Core, CallingConvention = CallingConvention.Cdecl)] internal static extern void monitor_system(out SystemSample sample);
        [DllImport(Core, CallingConvention = CallingConvention.Cdecl)] internal static extern int monitor_capture_start(uint sessionId);
        [DllImport(Core, CallingConvention = CallingConvention.Cdecl)] internal static extern int monitor_capture_state();
        [DllImport(Core, CallingConvention = CallingConvention.Cdecl)] internal static extern double monitor_frame_rate(uint pid, uint display);
        [DllImport(Core, CallingConvention = CallingConvention.Cdecl)] internal static extern void monitor_capture_stop();
    }
}
