$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$root = Split-Path $PSScriptRoot -Parent
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $root '.build\app\ChepioMonitor.exe'))
$members = [Reflection.BindingFlags]'Instance,NonPublic'
$settingsType = $assembly.GetType('Chepio.Monitor.Settings', $true)
$settings = [Activator]::CreateInstance($settingsType, $true)
$settingsType.GetField('Compact', $members).SetValue($settings, $true)
$dashboardType = $assembly.GetType('Chepio.Monitor.Dashboard', $true)
$ctor = $dashboardType.GetConstructor($members, $null, [Type[]]@($settingsType,[bool]), $null)
$dashboard = $ctor.Invoke(@($settings, $false))
$window = $dashboardType.GetProperty('Window', $members).GetValue($dashboard)

if ($window.Width -ne 260 -or $window.Height -ne 52 -or $window.WindowStyle -ne 'None') { throw 'Unexpected widget dimensions or window chrome' }
$cells = $window.FindName('CompactMetrics').Children
if ($cells.Count -ne 4 -or $window.FindName('Header').Visibility -ne 'Collapsed' -or
    $window.FindName('WidgetMenu').Visibility -ne 'Visible') { throw 'Widget controls or metrics missing' }

$values = @('9999','100%','100%','100%')
$details = @('осн. экран','105 °C','105 °C','1023 ГиБ')
for ($i = 0; $i -lt $cells.Count; $i++) {
    $lines = $cells[$i].Child.Children
    $lines[1].Text = $values[$i]
    $lines[2].Text = $details[$i]
}
$size = [Windows.Size]::new($window.Width, $window.Height)
$window.Content.Measure($size)
$window.Content.Arrange([Windows.Rect]::new([Windows.Point]::new(0,0), $size))
$window.Content.UpdateLayout()
$infinite = [Windows.Size]::new([double]::PositiveInfinity, [double]::PositiveInfinity)
foreach ($cell in $cells) {
    $column = $cell.Child
    $availableHeight = $cell.ActualHeight
    $usedHeight = 0
    foreach ($line in $column.Children) {
        $line.Measure($infinite)
        if ($line.DesiredSize.Width -gt $column.ActualWidth + 0.5) { throw ("Widget text '{0}' needs {1} of {2} available units" -f $line.Text,$line.DesiredSize.Width,$column.ActualWidth) }
        $usedHeight += $line.DesiredSize.Height
    }
    if ($usedHeight -gt $availableHeight + 0.5) { throw ("Widget rows need {0} of {1} available units" -f $usedHeight,$availableHeight) }
}
Write-Output 'PASS: four widget columns, long readings, smaller type and borderless 260 x 52 layout'
