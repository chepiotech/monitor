# Hardware measurements

The overview shows system-wide CPU utilization, used physical memory, the busiest detected GPU with a reported graphics load, and the displayed frame rate. The Devices view keeps integrated and discrete adapters separate. Selecting a device opens its named sensors with units.

| Reading | Source and interpretation |
| --- | --- |
| CPU load | Busy time as a percentage of total elapsed CPU time between two Windows samples. The initial reading needs two samples. |
| Physical memory | Total minus available physical bytes. Capacity is shown in GiB. Per-slot capacity and configured speed come from Windows inventory when available. |
| CPU temperature | Package or control/die sensor when available. A fallback uses the hottest actual core reading. Unsupported AMD register reads of zero are shown as missing. |
| GPU load and temperature | Vendor core/3D load and core temperature for the selected adapter. Other engines, memory junction temperature, clocks and VRAM remain accessible in Devices when reported. |
| Storage | Sensors supplied by the device. When hardware disks are unavailable, Windows' physical disk counters provide activity and read/write throughput. Fixed volumes also show free and total capacity. |
| Motherboard, fans, network and power | The library enumerates available hardware and its named readings, including nested controllers. Available measurements depend on device model and permissions. |

A dash means that the provider has no usable sample. A load of 0% is a valid idle reading. The library polls hardware on a background thread. Windows CPU and memory sampling runs independently.

For board and CPU sensors, install the official signed PawnIO driver if required and reopen the dashboard with administrator rights. The driver has its own installer. [PawnIO](https://pawnio.eu/)
