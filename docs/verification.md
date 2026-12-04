# Windows verification

## Live frame capture

Run `scripts/Test-Display.ps1` after building the application, in an interactive Windows session with ETW permission. The probe opens a small Direct3D 11 window, creates a DXGI flip-discard swap chain, clears and presents frames. It requests the same capture backend as the dashboard and uses the same primary-display window filter. With two or more screens it moves the rendering window to a secondary screen. Finally it closes the renderer and checks that old frame samples expire.

On 2026-12-04 the probe observed **58.1 displayed FPS** from its rendering process on a three-display Windows PC. The process ceased to qualify after moving to the secondary screen. Its frame rate expired after exit. This is a measurement of the test renderer. Individual games can use different presentation paths.

The pinned PresentMon 2.6.0 command explicitly selects `--v2_metrics` to obtain the `DisplayedTime` column. A regression test with a real renderer caught a schema mismatch that column-level tests could not detect.

## Sensors and UI

The Rust tests exercise CPU deltas, per-process, per-display and per-swap-chain isolation, missing values and sample expiration. Windows UI Automation verified hardware updates, device selection, the topmost style bit and compact-mode size changes in the normal desktop application.

An ordinary account could read GPU temperature and system utilization. With signed PawnIO 2.2.0 running and an elevated dashboard, diagnostics reported a CPU die temperature, a discrete GPU temperature, two NVMe devices and two DIMMs. Diagnostics output contains local device information and is kept out of the repository.

## Installer lifecycle

`scripts/Test-Installer.ps1 -InstallerPath <setup.exe>` requires a clean installation and registry entry. It installs the package, checks Windows registration, launches the installed executable for a real hardware reading, reinstalls to the same location and uninstalls. An unrelated test file must survive removal. The per-user 0.1.0 package and protected 0.2.0 package passed their lifecycle checks on Windows x64 on 2026-12-04.

The 0.2.0 test verified the sign-in task in Windows Task Scheduler, its executable and working directory, its interactive logon trigger and its highest run level. Disabling startup removed the task. Reinstalling preserved that choice. Enabling startup recreated it. Uninstall removed it along with the shortcut and registration.

## Published 0.2.0 on a desktop PC

On 2026-12-04 the downloaded x64 installer matched both its published checksum and the GitHub asset digest. Its SHA-256 was `334dd8afc8bd0e94e004cd9ea1a11c3149a85f2795e4b5f13502c6e450655297`. [GitHub release](https://github.com/chepiotech/monitor/releases/tag/v0.2.0) · [Windows build and installer checks](https://github.com/chepiotech/monitor/actions/runs/47310760736)

Starting the installed logon task from Task Scheduler opened the dashboard from Program Files. The panel was pinned on the upper display and showed 64 FPS from a Direct3D 11 test window on the primary display. Hardware diagnostics from the installed executable also returned CPU and discrete GPU temperatures, two storage devices and two DIMMs. The desktop session stayed open throughout this check. Game-specific compatibility and a full sign-out/sign-in cycle were outside this test.

## Widget size and controls

After building the desktop application, run `powershell.exe -STA -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test-WidgetLayout.ps1`. The test measures all four columns of the production WPF layout, including four-digit FPS, 100% load, a three-digit temperature and a four-digit RAM quantity.

On 2026-12-04 the window measured 260 × 52 physical pixels at 100% and 390 × 78 at 150% across three displays. Mouse dragging moved the widget. Its menu, **Ctrl+M** and a double-click switched views and restored the full dashboard's previous size. The application manifest and .NET Framework 4.8 runtime configuration enable scaling on each display. [Microsoft's WPF DPI settings](https://learn.microsoft.com/en-us/dotnet/framework/whats-new/#high-dpi-enhancements)

## Published 0.3.0 upgrade

The downloaded 0.3.0 installer matched the SHA-256 file and GitHub asset digest `9ab81b8fcd60e59ceb076f520f6e48934078734f51e5b27b4b52e468e021996d`. It upgraded an existing 0.2.0 installation. [Release and checksum](https://github.com/chepiotech/monitor/releases/tag/v0.3.0) · [Windows build and checks](https://github.com/chepiotech/monitor/actions/runs/47313728015)

After closing the widget, starting the registered task restored it at exactly the same coordinates on the upper screen, pinned and measuring 260 × 52 physical pixels. The installed widget displayed 64 FPS from a Direct3D 11 renderer on the primary display alongside live CPU and GPU load, both temperatures and RAM usage. The check used the current signed-in session.

## Published 0.4.1 on a desktop PC

The x64 installer downloaded on 2026-12-04 matched its manifest and GitHub asset digest `059eb8d7c0342aa7453b4dd3479fef0bdf482cea092f281723eaca93c18df6f8`. It upgraded 0.3.0 in Program Files, retained the existing sign-in task and restored the pinned widget at its previous position. [Release and checksum](https://github.com/chepiotech/monitor/releases/tag/v0.4.1) · [Windows build and checks](https://github.com/chepiotech/monitor/actions/runs/47318000476)

The installed widget displayed all 17 available thermometers on the test PC, including both memory modules, two storage devices and the motherboard controller. Removing one drive sensor, reopening through the scheduled task and checking the selection verified persistence. Restoring that sensor brought back all 17. Temporarily moving the RAM usage boundaries across the current reading produced red, orange and green in the running widget. The automatic rule was restored afterward. A Direct3D 11 test window on the primary display produced 63 displayed FPS.

Windows Explorer confirmed a notification-area entry for the installed process. The tray interaction test exercised hiding, editing while hidden, restoring and exiting the dashboard. The executable, downloaded installer and installed uninstaller matched the supplied icon at nine native sizes. The Start shortcut referenced the installed executable's first icon.

After building, run `scripts/Test-WidgetSensors.ps1` for sensor identity, reconnection, classification and threshold boundaries. Run `scripts/Test-WidgetLayout.ps1` in STA PowerShell for WPF color, accessible selection and layout checks. Run `scripts/Test-WidgetTray.ps1` from an interactive Windows desktop for the notification icon and menu.
