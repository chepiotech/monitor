param([Parameter(Mandatory=$true)][string]$InstallerPath)
$ErrorActionPreference = 'Stop'
$package = (Resolve-Path -LiteralPath $InstallerPath).Path
$reg = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\ChepioMonitor'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Chepio Monitor.lnk'
if ((Test-Path -LiteralPath $reg) -or (Test-Path -LiteralPath $shortcut)) { throw 'Use a profile without an existing Chepio Monitor installation for this test.' }
$dest = Join-Path ([IO.Path]::GetTempPath()) ('Chepio-Monitor-setup-test-' + [Guid]::NewGuid().ToString('N'))
function Run-Package([string]$File, [string]$Arguments) {
    $proc = Start-Process -FilePath $File -ArgumentList $Arguments -Wait -PassThru -WindowStyle Hidden
    if ($proc.ExitCode -ne 0) { throw "$File exited with $($proc.ExitCode)" }
}
Run-Package $package ("/S /D=" + $dest)
$record = Get-ItemProperty -LiteralPath $reg
if ($record.InstallLocation -ne $dest -or !(Test-Path -LiteralPath $shortcut)) { throw 'Registration or Start shortcut missing' }
foreach ($file in @('ChepioMonitor.exe','PresentMon.exe','monitor_core.dll','LibreHardwareMonitorLib.dll','Uninstall.exe',
        'sources\PawnIO.Modules-0.1.6.zip','third-party\LibreHardwareMonitor-NOTICES.txt','docs\user-guide.md')) {
    if (!(Test-Path -LiteralPath (Join-Path $dest $file))) { throw "Package omits $file" }
}
$root = Split-Path $PSScriptRoot -Parent
$buildDir = Join-Path $root '.build'
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null
$report = Join-Path $buildDir 'installed-diagnostics.txt'
Run-Package (Join-Path $dest 'ChepioMonitor.exe') ('--diagnostics "' + $report + '"')
if (!(Select-String -LiteralPath $report -Pattern 'RAM total [1-9][0-9]+ bytes' -Quiet)) { throw 'Installed application returned no memory reading' }
'PASS: offline install, registration, documentation, sources and live hardware'
Run-Package $package ("/S /D=" + $dest)
'PASS: reinstall in the same directory'
$sentinel = Join-Path $dest 'test-user-file.txt'
Set-Content -LiteralPath $sentinel -Encoding ASCII -Value 'Preserve user files'
Run-Package (Join-Path $dest 'Uninstall.exe') '/S'
$limit = [DateTime]::UtcNow.AddSeconds(12)
while ((Test-Path -LiteralPath $reg) -and [DateTime]::UtcNow -lt $limit) { Start-Sleep -Milliseconds 100 }
if ((Test-Path -LiteralPath $reg) -or (Test-Path -LiteralPath $shortcut)) { throw 'Uninstall registration remained' }
$remaining = @(Get-ChildItem -LiteralPath $dest -Force)
if ($remaining.Count -ne 1 -or $remaining[0].FullName -ne $sentinel) { throw 'Uninstall did not preserve exactly the unrelated file' }
Remove-Item -LiteralPath $sentinel
[IO.Directory]::Delete($dest, $false)
'PASS: uninstall, shortcuts and preservation of unrelated files'
