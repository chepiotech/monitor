// Core
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Chepio.Monitor
{
    internal static class Diagnostics
    {
        internal static int Write(string path)
        {
            try
            {
                using (var output = new StreamWriter(path, false, new UTF8Encoding(false)))
                {
                    SystemSample sample;
                    Native.monitor_system(out sample);
                    Thread.Sleep(350);
                    Native.monitor_system(out sample);
                    output.WriteLine("CPU load {0:0.0}% | RAM total {1} bytes, available {2} bytes", sample.CpuPercent, sample.TotalBytes, sample.AvailableBytes);
                    using (var reader = new HardwareReader())
                    {
                        reader.Read();
                        Thread.Sleep(350);
                        var snapshot = reader.Read();
                        foreach (var device in snapshot.Devices)
                        {
                            output.WriteLine("[{0}] {1}", device.Kind, device.Name);
                            foreach (var reading in device.Readings) output.WriteLine("  {0} = {1}", reading.Name, reading.Text);
                        }
                        foreach (string error in snapshot.Errors) output.WriteLine("Provider: " + error);
                        return sample.TotalBytes > 0 && snapshot.Devices.Any() ? 0 : 1;
                    }
                }
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(path, Environment.NewLine + ex.ToString()); } catch (IOException) { }
                return 1;
            }
        }
    }
}
