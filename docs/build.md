# Build and install

Use Windows x64, Windows PowerShell 5.1, .NET Framework 4.8 or later and 64-bit Rust. The release was built with Rust 1.90.0 and the `x86_64-pc-windows-gnu` host. A GNU toolchain can be installed with rustup on Windows without the Visual Studio C++ toolchain. The Rust crate has no external Cargo dependencies.

From the repository root run the following command.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Build.ps1 -Installer
```

The script runs the Rust tests, builds the native DLL, resolves the managed dependencies of LibreHardwareMonitor from its pinned distribution, compiles the desktop UI with the Windows x64 Framework compiler and builds the NSIS installer. It downloads missing inputs over HTTPS and verifies their SHA-256 values before use. Repeat builds reuse the verified cache in `.build/upstream`. Omit `-Installer` for the desktop build. [Dependency notices](../third-party/README.md)

| Output | Location |
| --- | --- |
| Directly runnable application and libraries | `.build/app/ChepioMonitor.exe` |
| Offline installer | `dist/ChepioMonitor-0.4.1-windows-x64-setup.exe` |
| Installer SHA-256 | Same directory, filename ending in `.exe.sha256` |

## Installation and removal

Open the setup executable and choose **Установить**. The completion page launches the application. The Chepio wordmark, application icon and welcome artwork follow the File Forge installer layout. The application and installer are unsigned. The release includes the installer's SHA-256 checksum. The separate PawnIO driver carries its publisher's digital signature.

The root file `Monitor Icon` is the supplied transparent PNG. The build scales it into nine icon frames from 16 to 256 pixels. Windows uses these frames for the desktop executable, tray, Start shortcut, installer and uninstaller. The desktop windows and setup welcome image use the same artwork.

With administrator consent the installer uses `%ProgramFiles%\Chepio Monitor` and registers a visible interactive logon task for the installing account. Standard users install under `%LOCALAPPDATA%\Programs\Chepio Monitor` with a current-user Run entry. To migrate a previous per-user installation to Program Files, remove the old copy through Windows Installed apps first. Window settings stay in the local profile.

The app appears in Start and in Windows Installed apps. Silent automation uses the NSIS `/S` switch. Close the dashboard before reinstalling or removing it. An in-place reinstall preserves the startup choice. Uninstall removes its startup registration, shortcut and application files. The separately installed hardware driver has its own removal entry.

## Verification

Run the interactive integration test from an elevated PowerShell or a session with ETW permission.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test-Display.ps1
```

The probe renders on the primary display and checks secondary-display exclusion if present. [Test results](verification.md)

## Publishing

A version tag triggers the Windows release workflow. It uses the pinned Rust GNU compiler on Windows Server 2022, checks the tag against the executable version, then exercises installation, diagnostics, reinstall and uninstall. It uploads the tested installer and its checksum to a draft before publishing. Ordinary branch pushes only update source. [Release workflow](https://github.com/chepiotech/monitor/blob/main/.github/workflows/release.yml)
