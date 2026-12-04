// Core
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Chepio.Monitor
{
    // A real DXGI swap chain makes this an integration check of Windows and PresentMon.
    internal static class DisplayProbe
    {
        [StructLayout(LayoutKind.Sequential)] private struct SwapDescription
        {
            public uint Width, Height, RefreshNumerator, RefreshDenominator, Format, Scanline, Scaling;
            public uint SampleCount, SampleQuality, Usage, Count;
            public IntPtr Window;
            public int Windowed, SwapEffect;
            public uint Flags;
        }
        [DllImport("d3d11")] private static extern int D3D11CreateDeviceAndSwapChain(IntPtr adapter, int type,
            IntPtr software, uint flags, IntPtr levels, uint count, uint sdk, ref SwapDescription desc,
            out IntPtr swap, out IntPtr device, out uint level, out IntPtr context);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Present(IntPtr self, uint interval, uint flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetBuffer(IntPtr self, uint index, ref Guid iid, out IntPtr buffer);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateView(IntPtr self, IntPtr buffer, IntPtr desc, out IntPtr view);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void Clear(IntPtr self, IntPtr view, [In]float[] color);
        private static T Method<T>(IntPtr obj, int index) where T : class
        {
            return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), index * IntPtr.Size), typeof(T)) as T;
        }
        private static void Render()
        {
            using (var form = new Form { Text = "Chepio DXGI verification", Width = 330, Height = 190, StartPosition = FormStartPosition.Manual })
            {
                var area = Screen.PrimaryScreen.WorkingArea;
                form.Location = new Point(area.Left + 36, area.Top + 48);
                form.Show();
                var desc = new SwapDescription { Width = 320, Height = 150, RefreshDenominator = 1, Format = 28, SampleCount = 1,
                    Usage = 32, Count = 2, Window = form.Handle, Windowed = 1, SwapEffect = 4 };
                IntPtr swap, device, context, buffer, view;
                uint featureLevel;
                Marshal.ThrowExceptionForHR(D3D11CreateDeviceAndSwapChain(IntPtr.Zero, 1, IntPtr.Zero, 0, IntPtr.Zero, 0, 7,
                    ref desc, out swap, out device, out featureLevel, out context));
                var texture = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
                Marshal.ThrowExceptionForHR(Method<GetBuffer>(swap, 9)(swap, 0, ref texture, out buffer));
                Marshal.ThrowExceptionForHR(Method<CreateView>(device, 9)(device, buffer, IntPtr.Zero, out view));
                var present = Method<Present>(swap, 8);
                var clear = Method<Clear>(context, 50);
                var clock = Stopwatch.StartNew();
                var color = new float[] { 0.06f, 0.2f, 0.16f, 1.0f };
                while (form.Visible && clock.Elapsed.TotalSeconds < 22)
                {
                    Application.DoEvents();
                    color[1] = (float)(0.24 + 0.06 * Math.Sin(clock.Elapsed.TotalSeconds));
                    clear(context, view, color);
                    Marshal.ThrowExceptionForHR(present(swap, 1, 0));
                    Thread.Sleep(12);
                }
                foreach (var obj in new[] { view, buffer, context, device, swap }) Marshal.Release(obj);
            }
        }

        [STAThread] private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--render") { Render(); return 0; }
            using (var log = new StreamWriter(args[0]) { AutoFlush = true })
            {
                Process renderer = null;
                try
                {
                    log.WriteLine("Displays {0}, primary source {1}", Screen.AllScreens.Length, Desktop.PrimarySource());
                    int state = Native.monitor_capture_start((uint)Process.GetCurrentProcess().SessionId);
                    if (state != 1) throw new Exception("Start returned " + state);
                    renderer = Process.Start(Process.GetCurrentProcess().MainModule.FileName, "--render");
                    uint pid = (uint)renderer.Id;
                    var deadline = Stopwatch.StartNew();
                    double fps = -1;
                    while (deadline.Elapsed.TotalSeconds < 15)
                    {
                        Thread.Sleep(350);
                        state = Native.monitor_capture_state();
                        if (state != 1) throw new Exception("ETW capture state " + state);
                        if (!Desktop.Candidates().Any(w => w.Pid == pid)) continue;
                        fps = Native.monitor_frame_rate(pid, Desktop.PrimarySource());
                        if (fps > 0) break;
                    }
                    log.WriteLine("DXGI window on primary: {0:0.0} FPS; any source: {1:0.0}", fps, Native.monitor_frame_rate(pid, Desktop.UnknownSource));
                    if (fps <= 0) throw new Exception("Expected displayed frames from the DXGI process");
                    var second = Screen.AllScreens.FirstOrDefault(s => !s.Primary);
                    if (second != null)
                    {
                        renderer.Refresh();
                        Desktop.Place(renderer.MainWindowHandle, second, null, null);
                        Thread.Sleep(900);
                        if (Desktop.Candidates().Any(w => w.Pid == pid)) throw new Exception("Secondary-monitor window still eligible");
                        log.WriteLine("Secondary display excluded");
                    }
                    renderer.CloseMainWindow();
                    if (!renderer.WaitForExit(3000)) throw new Exception("Renderer did not close");
                    Thread.Sleep(3000);
                    if (Native.monitor_frame_rate(pid, Desktop.UnknownSource) >= 0) throw new Exception("Stale FPS");
                    log.WriteLine("PASS: real frames, display attribution and expiry");
                    return 0;
                }
                catch (Exception ex) { log.WriteLine(ex.ToString()); return 1; }
                finally
                {
                    if (renderer != null && !renderer.HasExited) { renderer.CloseMainWindow(); renderer.WaitForExit(3000); }
                    Native.monitor_capture_stop();
                }
            }
        }
    }
}
