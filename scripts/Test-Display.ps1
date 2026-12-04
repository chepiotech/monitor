$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root '.build\display-check'
New-Item -ItemType Directory -Force -Path $build | Out-Null
foreach ($file in @('monitor_core.dll','PresentMon.exe')) {
    Copy-Item -LiteralPath (Join-Path $root ('.build\app\' + $file)) -Destination $build -Force
}
$test = Join-Path $build 'DisplayProbe.exe'
$files = @('app\Native.cs','app\Desktop.cs','tests\DisplayProbe.cs') | ForEach-Object { Join-Path $root $_ }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll ('/out:' + $test) $files
if ($LASTEXITCODE) { throw 'Display probe compilation failed' }
$report = Join-Path $build 'result.txt'
$proc = Start-Process -FilePath $test -ArgumentList ('"' + $report + '"') -PassThru -Wait -WindowStyle Hidden
Get-Content -LiteralPath $report
if ($proc.ExitCode) { throw 'Live FPS check failed. Run in an interactive Windows session with ETW permission.' }
