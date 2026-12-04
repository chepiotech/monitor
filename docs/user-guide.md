# Using Chepio Monitor

## Put the dashboard on the upper screen

On the first launch, the dashboard chooses the screen whose work area begins highest in Windows display settings. Drag the title bar, or open **••• → Разместить панель на экране** to choose a display. The menu identifies the primary screen. Closing the application saves its coordinates, display, size, compact mode, FPS setting and pin setting. If a saved display is disconnected, the dashboard opens on the primary display.

**Поверх окон** toggles always-on-top. Its highlighted border means pinning is active. Exclusive fullscreen may own its display, so put the dashboard on the upper display or use a borderless game window.

## Use the small desktop widget

Choose **Виджет** or press **Ctrl+M**. Its summary shows primary-display FPS, CPU and GPU load with temperatures, and RAM usage. Hover over the FPS reading to see its source. With only these four readings selected, the strip measures 260 × 52 logical pixels. Additional sensors appear underneath in two narrow columns. Scroll the list when there are more than ten rows.

Drag any reading to move the widget. Double-click a reading, press **Ctrl+M** or choose **⋮ → Развернуть панель** to return to the dashboard at its previous size. Open the menu with a right-click or **Shift+F10** for pinning, display, FPS and automatic startup controls. **Ctrl+T** also toggles pinning. Changing the mode, moving the widget and toggling pinning save those choices for the next sign-in.

## Choose components and colors

Open **⋮ → Настроить виджет…**. Check or uncheck FPS, CPU, GPU and RAM independently. The sensor list groups channels by device. Search by device model or reading name. **Все температуры** selects all live temperature channels, including newly discovered ones. Individual checkboxes change that selection. **Другие датчики** also lists fan speeds, clocks, loads and other numeric readings exposed by the hardware. Changes apply immediately. An empty widget keeps a **Выбрать показатели** button.

Open **Пороги цветов…**, choose a reading, enter its orange and red boundaries and press **Применить**. Set the direction to rising for temperatures or falling for low FPS. Green is within range. Orange starts at the warning boundary, and red starts at the critical boundary. The tooltip also gives the status in words. **По умолчанию** restores the automatic rule for that reading. A missing measurement shows a gray dash. [Default limits and units](sensors.md#widget-color-thresholds)

## Manage the widget from the notification area

Right-click the **Chepio Monitor** icon near the Windows clock. Choose **Скрыть в трей** to hide the window while monitoring continues. **Показать окно** or a double-click restores it. **Настроить виджет…** works while the panel is hidden. **Выход** closes the application and removes the icon. Windows may place the icon inside the notification area's overflow menu.

## Read game FPS

1. Make the game display the primary screen in Windows display settings. Start the game there.
2. Leave **••• → Измерять FPS** enabled. The overview identifies the window supplying frames. Clicking the dashboard on the other screen keeps the primary screen as the measurement target.
3. If several applications are rendering, use **••• → Источник FPS на основном экране** to select the game window. Automatic selection searches eligible windows in front-to-back order. Manual selection applies to the current process lifetime.
4. If the panel reports an ETW permissions error, press **Включить с правами администратора…** on the FPS card or use the same action in the menu. Windows also allows trace collection for members of Performance Log Users.

FPS uses the mean duration of displayed frames over the last two seconds, on the most active eligible swap chain for the selected process. Pausing, closing or minimizing the game eventually clears the number. Games whose rendering process has no eligible top-level window or whose presentation path omits display timing may have no reading.

## Open automatically at sign-in

Setup enables automatic startup for the installing account. Use **••• → Запускать при входе в Windows** to turn it off or back on. On the next Windows sign-in the panel opens with the saved monitor and pin settings. The interactive desktop becomes available after signing in.

An administrator installation uses the visible **Chepio Monitor** folder in Windows Task Scheduler. The task runs the protected application in Program Files with the current account's interactive token. Windows asks for consent to configure this once. There is no password prompt on each sign-in. Standard-user installations register a per-user Startup app and run with ordinary permissions. Both modes use built-in Windows features.

## Read hardware

Select **Устройства** and choose a CPU, GPU, DIMM, drive, volume, network adapter or controller. The list depends on the hardware. Separate graphics adapters have separate sensors. Hover over the overview's shortened device name to see the full name.

For missing CPU temperatures, open **••• → Драйвер температур PawnIO…**, install the official signed driver and reopen the dashboard with administrator rights. GPU readings often work under an ordinary account. [Sensor reference](sensors.md)

## Local troubleshooting

Settings are stored in `%LOCALAPPDATA%\Chepio\Monitor\settings.xml`. For a hardware report, run the installed application with `--diagnostics` and an output path. The file stays at the path you supplied.

```powershell
$app = "$env:ProgramFiles\Chepio Monitor\ChepioMonitor.exe"
if (!(Test-Path -LiteralPath $app)) { $app = "$env:LOCALAPPDATA\Programs\Chepio Monitor\ChepioMonitor.exe" }
& $app --diagnostics "$env:TEMP\chepio-monitor.txt" | Out-Null
```
