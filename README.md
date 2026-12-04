# Chepio Monitor

A Windows x64 desktop monitor for a gaming PC with more than one screen. Keep the dashboard on the upper screen and read the game's displayed FPS on the primary screen alongside CPU, GPU and memory use.

[Download the Windows x64 installer](https://github.com/chepiotech/monitor/releases/download/v0.4.1/ChepioMonitor-0.4.1-windows-x64-setup.exe) · [Release and checksum](https://github.com/chepiotech/monitor/releases/tag/v0.4.1)

Open the installer, choose **Установить**, then move the dashboard with **••• → Разместить панель на экране**. Enable **Поверх окон** to pin it. If the FPS card requests trace access, choose its administrator button. The signed PawnIO driver and elevated sensor access may be needed for CPU temperature.

Choose **Виджет** for a compact panel with FPS, load, memory and all available component temperatures. Right-click its Windows tray icon and choose **Настроить виджет…** to add or remove readings and set their green, orange and red boundaries. The same menu hides, restores or exits the application. Drag the readings to move the widget. Double-click a reading or press **Ctrl+M** to restore the full dashboard.

The window opens at Windows sign-in. An administrator installation registers a visible logon task for that account so the sensors and FPS can start with the needed permissions. **••• → Запускать при входе в Windows** controls automatic launch.

## Project documentation

- [Build, install and uninstall](docs/build.md)
- [Using the dashboard and measuring game FPS](docs/user-guide.md)
- [Hardware measurements and missing readings](docs/sensors.md)
- [Delivery stages and acceptance criteria](docs/development.md)
- [Architecture and technology choices](docs/decisions/0001-windows-telemetry.md)
- [Windows sign-in and startup permissions](docs/decisions/0002-start-at-sign-in.md)
- [Live verification results](docs/verification.md)

The first release targets Windows 10 22H2 and Windows 11 x64. The interface and installer use Russian.
