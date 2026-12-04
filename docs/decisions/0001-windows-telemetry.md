# Windows telemetry and desktop architecture

Accepted on 2026-12-04 for the first Windows x64 release.

## Workload

The panel refreshes roughly once per second. It needs to remain responsive while a driver responds slowly, an ETW capture is unavailable, a monitor is unplugged, or a sensor has no value. Games may render on a different screen from the dashboard.

## Choices

| Approach | Benefits | Tradeoffs for this application |
| --- | --- | --- |
| Rust and raw Win32 throughout | Small native binaries with direct access to performance APIs | Sensor support across motherboard and GPU vendors requires a managed bridge or substantial driver-specific maintenance. A hand-built control tree adds DPI and accessibility work. |
| C# and WPF throughout | Native desktop controls and direct access to the sensor library | Per-frame parsing would add allocations to the managed process during games. |
| Rust telemetry and a WPF window | A small Rust core owns time-sensitive measurements. WPF provides keyboard navigation and a direct interface to managed sensor providers. | Two compilers and a versioned, x64 C ABI must be verified together. |

The application uses the third approach. Windows supplies .NET Framework 4.8 or later on the supported systems. The Rust core uses the standard library and Windows APIs. The installer uses the native NSIS toolchain and the right-aligned Chepio signature used by File Forge.

## Measurement boundaries

- CPU utilization uses differences in Windows idle, kernel and user times. Physical RAM uses available and total bytes from Windows.
- LibreHardwareMonitor supplies temperatures, GPU load, per-device metrics and inventory. Hardware, firmware, the PawnIO driver and process permissions determine which readings are available.
- PresentMon supplies ETW display timing. A stream is identified by process and swap chain. Window placement determines which processes belong to the primary screen. Display metadata narrows the sample when available.
- The dashboard uses Windows' topmost window behavior. Exclusive fullscreen and the secure desktop have their own presentation rules. Moving the dashboard leaves the FPS source on the primary screen.
- The application stores placement and options in the user's local profile. Collection runs on the PC.

## Upstream references

- Windows defines the semantics of its CPU time fields and physical memory counters. [GetSystemTimes](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes) and [GlobalMemoryStatusEx](https://learn.microsoft.com/windows/win32/api/sysinfoapi/nf-sysinfoapi-globalmemorystatusex)
- PresentMon 2.6.0 documents CSV units, display metadata and trace permissions. [Console reference](https://github.com/GameTechDev/PresentMon/blob/v2.6.0/README-ConsoleApplication.md)
- LibreHardwareMonitor 0.9.6 identifies supported hardware and sensor access requirements. [Library and examples](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6)
