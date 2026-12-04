$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Windows.Forms
$root = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $root '.build\app'
$env:Path = $stage + ';' + $env:Path
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $stage 'ChepioMonitor.exe'))
$members = [Reflection.BindingFlags]'Instance,NonPublic'
$settingsType = $assembly.GetType('Chepio.Monitor.Settings',$true)
$options = [Activator]::CreateInstance($settingsType,$true)
$settingsType.GetField('Compact',$members).SetValue($options,$true)
$settingsType.GetField('Fps',$members).SetValue($options,$false)
$type = $assembly.GetType('Chepio.Monitor.Dashboard',$true)
$dashboard = $type.GetConstructors($members)[0].Invoke(@($options,$false))
$window = $type.GetProperty('Window',$members).GetValue($dashboard)
$window.Title = 'Chepio Monitor tray verification'
function Pump { [Windows.Threading.Dispatcher]::CurrentDispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle) }
try {
    $window.Show(); Pump
    $icon = $type.GetField('tray',$members).GetValue($dashboard)
    if (!$icon -or !$icon.Visible) { throw 'Notification icon missing' }
    $expected = [Drawing.Icon]::new((Join-Path $root '.build\branding\Monitor.ico'),$icon.Icon.Size)
    $a = $icon.Icon.ToBitmap(); $b = $expected.ToBitmap()
    try {
        for ($y=0; $y -lt $a.Height; $y++) { for ($x=0; $x -lt $a.Width; $x++) {
            if ($a.GetPixel($x,$y).ToArgb() -ne $b.GetPixel($x,$y).ToArgb()) { throw 'Notification icon differs from supplied artwork' }
        } }
    } finally { $a.Dispose(); $b.Dispose(); $expected.Dispose() }
    $menu = $icon.ContextMenuStrip
    $menu.Items[0].PerformClick(); Pump
    if ($window.WindowState -ne 'Minimized' -or $window.ShowInTaskbar) { throw 'Tray hide did not remove the window from the taskbar' }
    $menu.Items[2].PerformClick(); Pump
    $editor = $type.GetField('editor',$members).GetValue($dashboard)
    $editorWindow = $editor.GetType().GetField('Window',$members).GetValue($editor)
    if (!$editorWindow.IsVisible) { throw 'Tray could not open settings with the widget hidden' }
    $editorWindow.Close(); Pump
    $menu.Items[0].PerformClick(); Pump
    if ($window.WindowState -ne 'Normal' -or !$window.ShowInTaskbar) { throw 'Tray did not restore window' }
    $menu.Items[$menu.Items.Count-1].PerformClick(); Pump
    if ($window.IsVisible -or $icon.Visible) { throw 'Exit left the window or notification icon visible' }
    Write-Output 'PASS: notification icon, hide, settings while hidden, show and exit'
} finally {
    if ($window.IsVisible) { $window.Close() }
}
