# Development and verification

The application has two independent display choices. Windows designates the primary display used for game attribution. The user places the dashboard on any display and can pin it above ordinary windows. A missing measurement must be distinguishable from a measured zero.

| Stage | What to deliver | Why | Acceptance check |
| --- | --- | --- | --- |
| 1. Product and architecture | Target platform, sources of measurements, packaging and this delivery record | Define what the numbers mean before building the UI | Review each requested capability against a named source or Windows API |
| 2. Native telemetry | Rust CPU and memory sampler, per-swap-chain FPS computation and capture lifecycle | Sample actual frame presentation independently of dashboard repainting | Exercise distinct processes, swap chains, display IDs, invalid samples and stale data |
| 3. Sensors and inventory | Enumerate devices and sensor units, read hardware off the UI thread | Expose the devices available on the user's particular PC | Inspect a live hardware snapshot and exercise missing sensors |
| 4. Desktop dashboard | Overview, device details, compact mode, topmost control, independent screen placement and persisted preferences | Keep key readings legible on a second monitor | Launch the application, switch modes and verify restoration and visibility |
| 5. Windows setup | Build an offline per-user installer with the Chepio identity, dependency notices, corresponding sources and uninstall support | A recipient can install the whole application from one download | Install into a clean location, launch, reinstall and uninstall |
| 6. Release | User guide, repeatable build, verification results and versioned download with SHA-256 | Deliver an identifiable, testable Windows binary | Verify the published digest and exercise the downloaded installer on Windows |

Each stage is a separate change pushed to GitHub after its checks. The release guide records the environment and distinguishes hardware observations from synthetic test cases.

Version 0.2 adds automatic startup. Its design and the three follow-up milestones are recorded in [Start the panel when the user signs in](decisions/0002-start-at-sign-in.md).

## Desktop widget

| Stage | Change and purpose | Acceptance check |
| --- | --- | --- |
| 1. Layout | Replace the compact window's title bar, toolbar and status line with four small readings and one menu. Keep the saved compact preference so existing installations can open the widget. | A 260 × 52 logical-pixel window shows primary-screen FPS, CPU and GPU load and temperatures, and RAM usage. |
| 2. Controls | Let the user drag the readings, return to the dashboard, change pinning and close the widget. Use the dashboard's existing sampler and sign-in setting. | Switch with the mouse and keyboard, check the full dashboard's original size and restore the widget after closing. |
| 3. Delivery | Publish the Windows installer and verify the upgraded application in an interactive session. | Start the installed widget through the registered logon task, check its physical screen and measure FPS from a test renderer on the primary display. |

## Component temperatures and notification area

| Stage | Change and purpose | Acceptance check |
| --- | --- | --- |
| 1. Sensor selection | Identify hardware channels by provider ID. Show every reported temperature by default and save individual choices across launches. | Distinguish current temperatures from drive warning thresholds and DIMM configuration. Reconnect a selected sensor and read a legacy settings file. |
| 2. Widget and editor | Add a compact, scrollable sensor list and a searchable settings window. Allow adding or removing summary readings and individual hardware channels. | Change the list live, hide every reading, recover through settings and restore the original four-column strip. |
| 3. Tray and release | Add show, hide, settings and exit actions to the Windows notification area. Publish and install the upgrade. | Restore the widget from the tray, exit cleanly, relaunch via the sign-in task and verify saved choices with real hardware. |

The widget also needs numeric severity colors. Use device-reported temperature thresholds where applicable and configurable display thresholds for other readings. Check both boundaries, low-FPS direction, missing samples and saved overrides before publishing.

Use the supplied `Monitor Icon` PNG as the application icon master. Generate the Windows icon sizes at build time and check the notification icon, desktop windows, installer and Start shortcut against that source.
