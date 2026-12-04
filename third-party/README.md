# Components distributed with Chepio Monitor 0.1.0

The application dynamically loads unmodified sensor libraries and runs the unmodified PresentMon console executable. The installed `third-party` directory contains the notices. The installed `sources` directory contains corresponding source archives for the MPL libraries and the embedded PawnIO modules. Users may replace the covered libraries and inspect, modify, rebuild or debug their replacements under the respective licenses.

| Component | Version and license | Source |
| --- | --- | --- |
| LibreHardwareMonitorLib | 0.9.6, MPL-2.0 plus the bundled notices | [Release source](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/3d331e3370efb858411f19511373eff65a218701) |
| Embedded PawnIO modules | 0.1.6, LGPL-2.1-or-later, copyright namazso and contributors. The owner approved bundling these modules with their licenses and sources on 2026-12-04. | [Matching module release](https://github.com/namazso/PawnIO.Modules/tree/0.1.6) |
| RAMSPDToolkit-NDD | 1.4.2, MPL-2.0 | [Release source](https://github.com/Blacktempel/RAMSPDToolkit/tree/3b47b960e0830fef344624ad5e389675d5f0a1ce) |
| DiskInfoToolkit | 1.1.2, MPL-2.0 | [Release source](https://github.com/Blacktempel/DiskInfoToolkit/tree/25319eae5781e75bcf141e844ceab2afe94d40ea) |
| BlackSharp.Core | 1.0.7, MPL-2.0 | [Release source](https://github.com/Blacktempel/BlackSharp/tree/c70b735c6cec123ee8a046ac4a0bc6c606f52cf0) |
| HidSharp | 2.6.4, Apache-2.0, copyright James F. Bellinger | [Package with license](https://www.nuget.org/packages/HidSharp/2.6.4) |
| System.Buffers, System.Memory, System.Numerics.Vectors, System.Runtime.CompilerServices.Unsafe | 4.6.1, 4.6.3, 4.6.1 and 6.1.2 respectively, MIT | [.NET maintenance packages](https://github.com/dotnet/maintenance-packages) |
| PresentMon console | 2.6.0, MIT, copyright Intel Corporation. Its third-party file includes AMD, NVIDIA and the Chromium Embedded Framework notices. | [Console release](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.0) |
| Rust standard library | 1.90.0, MIT or Apache-2.0, with component-specific notices in Rust-library-1.90.html | [Rust release](https://github.com/rust-lang/rust/tree/1.90.0) |
| NSIS installer stub | 3.11, zlib with component-specific terms in NSIS-COPYING.txt | [NSIS license](https://nsis.sourceforge.io/License) |

The signed PawnIO system driver is a separate optional installation from the publisher. Chepio Monitor ships the upstream modules contained in the sensor DLL. The Windows operating system supplies WPF, Win32 and .NET Framework. [PawnIO official edition](https://pawnio.eu/)
