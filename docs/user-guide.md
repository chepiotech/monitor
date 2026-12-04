# Using Chepio Monitor

## Put the dashboard on the upper screen

On the first launch, the dashboard chooses the screen whose work area begins highest in Windows display settings. Drag the title bar, or open **••• → Разместить панель на экране** to choose a display. The menu identifies the primary screen. Closing the application saves its coordinates, display, size, compact mode, FPS setting and pin setting. If a saved display is disconnected, the dashboard opens on the primary display.

**Поверх окон** toggles always-on-top. Its highlighted border means pinning is active. **Компактно** shows FPS, CPU, GPU and RAM with temperatures below the load readings. Use **Ctrl+T** to pin and **Ctrl+M** to switch size. Exclusive fullscreen may own its display, so put the dashboard on the upper display or use a borderless game window.

## Read game FPS

1. Make the game display the primary screen in Windows display settings. Start the game there.
2. Leave **••• → Измерять FPS** enabled. The overview identifies the window supplying frames. Clicking the dashboard on the other screen keeps the primary screen as the measurement target.
3. If several applications are rendering, use **••• → Источник FPS на основном экране** to select the game window. Automatic selection searches eligible windows in front-to-back order. Manual selection applies to the current process lifetime.
4. If the panel reports an ETW permissions error, use **••• → Запустить с правами администратора…**. Windows also allows trace collection for members of Performance Log Users. The application does not change group membership.

FPS uses the mean duration of displayed frames over the last two seconds, on the most active eligible swap chain for the selected process. Pausing, closing or minimizing the game eventually clears the number. Games whose rendering process has no eligible top-level window or whose presentation path omits display timing may have no reading.

## Read hardware

Select **Устройства** and choose a CPU, GPU, DIMM, drive, volume, network adapter or controller. The list depends on the hardware. Separate graphics adapters have separate sensors. Hover over the overview's shortened device name to see the full name.

For missing CPU temperatures, open **••• → Драйвер температур PawnIO…**, install the official signed driver and reopen the dashboard with administrator rights. GPU readings often work under an ordinary account. [Sensor reference](sensors.md)

## Local troubleshooting

Settings are stored in `%LOCALAPPDATA%\Chepio\Monitor\settings.xml`. For a hardware report, run the installed application with `--diagnostics` and an output path. The file stays at the path you supplied.

```powershell
& "$env:LOCALAPPDATA\Programs\Chepio Monitor\ChepioMonitor.exe" --diagnostics "$env:TEMP\chepio-monitor.txt" | Out-Null
```
