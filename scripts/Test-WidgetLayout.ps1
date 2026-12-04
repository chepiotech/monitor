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

$options = $settingsType.GetField('Widget', $members).GetValue($settings)
$set = $options.GetType().GetMethod('Set', $members)
$catalog = $dashboardType.GetField('sensors', $members).GetValue($dashboard)
$editorType = $assembly.GetType('Chepio.Monitor.WidgetEditor', $true)
$editor = $editorType.GetConstructors($members)[0].Invoke(@($options,$catalog,[Action]{}))
$picker = $editorType.GetField('Window',$members).GetValue($editor)
if ($picker.FindName('Summary').Children.Count -ne 4 -or !$picker.FindName('AllTemperatures').IsChecked) { throw 'Editor defaults do not match widget' }
$fpsCheck = $picker.FindName('Summary').Children[0]
$peer = [Windows.Automation.Peers.CheckBoxAutomationPeer]::new($fpsCheck)
$toggle = [Windows.Automation.Provider.IToggleProvider].GetMethod('Toggle')
$toggle.Invoke($peer,@())
if ($options.GetType().GetMethod('Shows',$members).Invoke($options,@('FPS'))) { throw 'Windows accessibility toggle did not change the saved selection' }
$toggle.Invoke($peer,@())
foreach ($key in @('FPS','CPU','GPU','RAM')) { $set.Invoke($options,@($key,$false,$null)) }
$rebuild = $dashboardType.GetMethod('RebuildWidget',$members)
$rebuild.Invoke($dashboard,@())
if ($window.FindName('ChooseReadings').Visibility -ne 'Visible') { throw 'Empty widget cannot reopen settings' }
$snapshot = [Activator]::CreateInstance($assembly.GetType('Chepio.Monitor.HardwareSnapshot'),$true)
$device = [Activator]::CreateInstance($assembly.GetType('Chepio.Monitor.Device'),$true)
$device.Name = 'Test board'
$device.GetType().GetField('Kind',$members).SetValue($device,'SuperIO')
$device.GetType().GetField('Id',$members).SetValue($device,'test/board')
for ($i=0; $i -lt 24; $i++) {
    $reading = [Activator]::CreateInstance($assembly.GetType('Chepio.Monitor.Reading'),$true)
    $reading.Name = 'Probe ' + $i; $reading.Text = '40 °C'
    $reading.GetType().GetField('Kind',$members).SetValue($reading,'Temperature')
    $reading.GetType().GetField('Id',$members).SetValue($reading,'test/board/temperature/'+$i)
    if ($i -lt 3) { $reading.GetType().GetField('Value',$members).SetValue($reading,[double]@(69,70,85)[$i]) }
    $device.Readings.Add($reading)
}
$snapshot.GetType().GetField('Devices',$members).GetValue($snapshot).Add($device)
$catalog.GetType().GetMethod('Update',$members).Invoke($catalog,@($snapshot))
$rebuild.Invoke($dashboard,@())
$editorType.GetMethod('Refresh',$members).Invoke($editor,@())
if ($window.FindName('SensorRows').Children.Count -ne 24 -or $dashboardType.GetField('widgetHeight',$members).GetValue($dashboard) -gt 190) { throw 'Sensor rows do not fit the bounded scrolling region' }
$picker.FindName('Search').Text = 'Probe 23'
if ($picker.FindName('Channels').Children.Count -ne 2) { throw 'Search did not isolate one sensor under its device header' }
Write-Output 'PASS: editor, sensor search, individual choices, bounded layout and empty-widget recovery'

$colors = @('#FF85E1A4','#FFFFB35D','#FFFF7D7C','#FF9DABB2')
foreach ($row in $window.FindName('SensorRows').Children) {
    $value = $row.Children[0]
    $id = [Windows.Automation.AutomationProperties]::GetAutomationId($value)
    $index = [int]$id.Substring($id.LastIndexOf('/') + 1)
    if ($value.Foreground.Color.ToString() -ne $colors[[Math]::Min(3,$index)]) { throw ("Wrong displayed color for " + $id) }
}
$thresholdType = $assembly.GetType('Chepio.Monitor.ThresholdEditor',$true)
$limits = $thresholdType.GetConstructors($members)[0].Invoke(@($options,$catalog,[Action]{}))
$dialog = $thresholdType.GetField('window',$members).GetValue($limits)
$dialog.FindName('Warning').Text = '55'; $dialog.FindName('Critical').Text = '25'
$limits.GetType().GetMethod('Apply',$members).Invoke($limits,@())
if ($dialog.FindName('Result').Text -ne 'Пороги сохранены.') { throw 'FPS threshold editor failed' }
$dialog.FindName('Critical').Text = '60'
$limits.GetType().GetMethod('Apply',$members).Invoke($limits,@())
if ($dialog.FindName('Result').Text -eq 'Пороги сохранены.') { throw 'Reversed FPS thresholds accepted' }
Write-Output 'PASS: displayed green, orange, red and gray plus threshold editor validation'
