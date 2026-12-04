# Chepio Monitor 0.2.0

The dashboard now opens automatically when you sign in to Windows. Administrator setup installs the application in Program Files and registers a visible logon task for the installing account. It can start with CPU sensor and game FPS access after one-time Windows consent. A standard-user setup uses the current user's Startup apps. Change the setting under **••• → Запускать при входе в Windows**.

The Russian-language Windows x64 dashboard shows CPU and GPU load, temperatures, physical RAM, storage, network interfaces and supported board sensors. The compact panel can stay pinned on a second display while the game runs on the primary display.

Open the Windows x64 setup executable attached to this release. Setup includes the desktop application, PresentMon, the sensor libraries, documentation, licenses and corresponding sources. Windows 10 22H2 or Windows 11 with .NET Framework 4.8 or later is required.

For CPU die temperatures on supported hardware, install the signed PawnIO driver from the application's menu. If Windows restricts frame tracing, the FPS card can relaunch the dashboard with administrator rights. A dash indicates a missing measurement.

The accompanying SHA-256 file identifies the downloadable installer. The application and installer are unsigned.
