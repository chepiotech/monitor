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

## Widget color thresholds

Custom thresholds take priority and follow the individual sensor's provider ID. Comparisons use unrounded samples and include the boundary itself. NVMe composite temperature uses the drive's reported warning and critical temperatures when both are valid. DIMM temperature uses the module's high and critical-high settings when available. Sensor resolution, alarm settings and temperature distances stay out of the list of current temperatures.

| Default display profile | Orange | Red |
| --- | ---: | ---: |
| Ryzen 7 9800X3D CPU temperature | 85 °C | 95 °C |
| Reference RTX 5080 GPU core | 78 °C | 88 °C |
| Other CPU / GPU temperatures | 80 / 75 °C | 90 / 85 °C |
| GPU memory temperature | 85 °C | 95 °C |
| Memory / storage without applicable device thresholds | 55 / 65 °C | 75 / 75 °C |
| Other temperatures | 70 °C | 85 °C |
| Utilization | ≥ 85% | ≥ 95% |
| FPS | ≤ 50 FPS | ≤ 30 FPS |

The two named processor profiles use the manufacturers' published maximums. The app places their warning 10 °C earlier. The other fallback temperatures, utilization percentages and FPS boundaries are editable display preferences. High GPU utilization can be expected in a game. The editor identifies the source of each rule. [AMD Ryzen 7 9800X3D specifications](https://www.amd.com/en/products/processors/desktops/ryzen/9000-series/amd-ryzen-7-9800x3d.html) · [NVIDIA RTX 5080 specifications](https://www.nvidia.com/en-us/geforce/graphics-cards/50-series/rtx-5080/)

For a fan, clock or other reading with no general profile, the widget displays the number in neutral text until you set thresholds. The editor shows the input units. Throughput thresholds use bytes per second even when the widget abbreviates the displayed rate.
