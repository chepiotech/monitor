// Core
using System;
using System.Diagnostics;
using System.Threading;

namespace Chepio.Monitor
{
    internal sealed class FrameSample
    {
        internal double Rate = -1;
        internal string Source = "Ожидание игры на основном экране";
        internal int State;
    }

    internal sealed class Sampling : IDisposable
    {
        private readonly ManualResetEvent stopping = new ManualResetEvent(false);
        private readonly AutoResetEvent changed = new AutoResetEvent(false);
        private readonly Thread hardwareThread, frameThread;
        internal volatile HardwareSnapshot Hardware;
        internal volatile FrameSample Frames = new FrameSample();
        internal volatile string HardwareError;
        internal volatile bool FpsEnabled;
        internal volatile uint SelectedPid;

        internal Sampling(bool fps)
        {
            FpsEnabled = fps;
            hardwareThread = new Thread(PollHardware) { IsBackground = true, Name = "Hardware sensors" };
            frameThread = new Thread(PollFrames) { IsBackground = true, Name = "Display frames" };
            hardwareThread.Start();
            frameThread.Start();
        }

        internal void RefreshCapture(bool enabled)
        {
            FpsEnabled = enabled;
            changed.Set();
        }

        private void PollHardware()
        {
            do
            {
                try
                {
                    using (var reader = new HardwareReader())
                    {
                        do { Hardware = reader.Read(); HardwareError = null; } while (!stopping.WaitOne(1000));
                    }
                    return;
                }
                catch (Exception ex) { HardwareError = ex.GetBaseException().Message; Hardware = null; }
            } while (!stopping.WaitOne(5000));
        }

        private void PollFrames()
        {
            var signals = new WaitHandle[] { stopping, changed };
            uint session = (uint)Process.GetCurrentProcess().SessionId;
            bool restart = true;
            int state = 0;
            try
            {
                while (!stopping.WaitOne(0))
                {
                    if (restart)
                    {
                        Native.monitor_capture_stop();
                        state = FpsEnabled ? Native.monitor_capture_start(session) : 0;
                        restart = false;
                    }
                    if (state == 1) state = Native.monitor_capture_state();
                    var sample = new FrameSample { State = state };
                    if (state == 1)
                    {
                        uint display = Desktop.PrimarySource();
                        uint selected = SelectedPid;
                        foreach (var target in Desktop.Candidates())
                        {
                            if (selected != 0 && target.Pid != selected) continue;
                            double rate = Native.monitor_frame_rate(target.Pid, display);
                            if (rate < 0) continue;
                            sample.Rate = rate;
                            sample.Source = target.Title;
                            break;
                        }
                        if (selected != 0 && sample.Rate < 0) sample.Source = "Ожидание кадров выбранного окна";
                    }
                    else if (state == 0) sample.Source = "Счётчик FPS выключен";
                    else if (state == 2) sample.Source = "Для FPS нужны права ETW · см. меню";
                    else if (state == 3) sample.Source = "PresentMon отсутствует · переустановите приложение";
                    else sample.Source = "Сбой захвата FPS · повторите в меню";
                    Frames = sample;
                    int signal = WaitHandle.WaitAny(signals, 750);
                    if (signal == 0) return;
                    restart = signal == 1;
                }
            }
            catch (Exception ex) { Frames = new FrameSample { State = 4, Source = "Ошибка FPS · " + ex.GetBaseException().Message }; }
            finally { Native.monitor_capture_stop(); }
        }

        public void Dispose()
        {
            stopping.Set();
            frameThread.Join(3000);
            hardwareThread.Join(750);
        }
    }
}
