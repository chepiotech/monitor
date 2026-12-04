$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $root '.build\app'
$check = Join-Path $stage 'WidgetSelectionTest.exe'
$files = @('app\Hardware.cs','app\WidgetSelection.cs','app\WidgetSensors.cs','app\ThresholdRule.cs','tests\WidgetSelectionTest.cs') | ForEach-Object { Join-Path $root $_ }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:exe /platform:x64 /codepage:65001 /r:System.Management.dll /r:System.Xml.Linq.dll ('/r:' + (Join-Path $stage 'LibreHardwareMonitorLib.dll')) ('/out:' + $check) $files
if ($LASTEXITCODE) { throw 'Sensor selection test compilation failed' }
& $check
if ($LASTEXITCODE) { throw 'Sensor selection regression' }
