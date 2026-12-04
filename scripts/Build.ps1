param([switch]$Installer)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Dependencies.ps1')
$stage = Join-Path $repoRoot '.build\app'
New-Item -ItemType Directory -Force -Path $stage | Out-Null
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Windows x64 and .NET Framework 4.8 or later are required.' }
$cargo = Get-Command cargo.exe -ErrorAction SilentlyContinue
if (!$cargo) {
    $portable = Join-Path $repoRoot '.build\rustup\toolchains\1.90.0-x86_64-pc-windows-gnu\bin'
    if (!(Test-Path -LiteralPath (Join-Path $portable 'cargo.exe'))) { throw 'Install Rust 1.90 or later with an x64 Windows target.' }
    $env:Path = $portable + ';' + $env:Path
    $env:CARGO_HOME = Join-Path $repoRoot '.build\cargo'
}
$manifest = Join-Path $repoRoot 'native\Cargo.toml'
& cargo.exe test --locked --offline --manifest-path $manifest
if ($LASTEXITCODE) { throw 'Rust tests failed' }
& cargo.exe build --locked --offline --release --manifest-path $manifest
if ($LASTEXITCODE) { throw 'Rust build failed' }
Copy-Item -LiteralPath (Join-Path $repoRoot 'native\target\release\monitor_core.dll') -Destination $stage -Force
Copy-SensorLibraries $stage
Copy-Item -LiteralPath (Join-Path $repoRoot 'app\ChepioMonitor.exe.config') -Destination $stage -Force
$pm = Get-VerifiedFile 'PresentMon.exe' 'https://github.com/GameTechDev/PresentMon/releases/download/v2.6.0/PresentMon-2.6.0-x64.exe' 'b2a706bc6ad475749e3b7e3409263aa1e6906d45bdcf993f6dbc0f660188f1af'
Copy-Item -LiteralPath $pm -Destination $stage -Force
$source = Join-Path $repoRoot 'app'
$arguments = @('/nologo','/utf8output','/codepage:65001','/target:winexe','/platform:x64','/optimize+',
    '/r:System.Core.dll','/r:System.Xml.Linq.dll','/r:System.Management.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',
    '/r:System.Xaml.dll','/r:Microsoft.CSharp.dll',('/r:' + $stage + '\LibreHardwareMonitorLib.dll'),
    ('/resource:' + $source + '\Dashboard.xaml,Dashboard.xaml'),('/resource:' + $source + '\WidgetEditor.xaml,WidgetEditor.xaml'),('/win32manifest:' + $source + '\Monitor.manifest'),
    ('/resource:' + $source + '\ThresholdEditor.xaml,ThresholdEditor.xaml'),
    ('/out:' + $stage + '\ChepioMonitor.exe'))
foreach ($lib in @('WindowsBase','PresentationCore','PresentationFramework')) {
    $arguments += '/r:' + (Join-Path $framework ("WPF\$lib.dll"))
}
$art = Join-Path $repoRoot '.build\branding'
& (Join-Path $repoRoot 'installer\Make-Art.ps1') -Destination $art
$arguments += '/win32icon:' + (Join-Path $art 'Monitor.ico')
$arguments += '/resource:' + (Join-Path $art 'Monitor.ico') + ',Monitor.ico'
$arguments += @(Get-ChildItem -LiteralPath $source -Filter '*.cs' | Select-Object -ExpandProperty FullName)
& $compiler $arguments
if ($LASTEXITCODE) { throw 'Desktop compilation failed' }
Write-Output (Join-Path $stage 'ChepioMonitor.exe')
if ($Installer) { & (Join-Path $PSScriptRoot 'Package.ps1') }
