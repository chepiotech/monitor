param([Parameter(Mandatory=$true)][string]$InstallerPath)
$ErrorActionPreference = 'Stop'
$package = (Resolve-Path -LiteralPath $InstallerPath).Path
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$admin = (New-Object Security.Principal.WindowsPrincipal $identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
$keyPath = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\ChepioMonitor'
$prefKey = 'HKCU:\Software\Chepio\Monitor'
$savedPreference = [Microsoft.Win32.Registry]::GetValue('HKEY_CURRENT_USER\Software\Chepio\Monitor', 'StartAtLogon', $null)
$taskName = 'Dashboard-' + $identity.User.Value
$taskPath = '\Chepio Monitor\'
if ($admin) {
    $reg = 'HKLM:\' + $keyPath
    $shortcut = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Chepio Monitor.lnk'
    $dest = Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'Chepio Monitor'
} else {
    $reg = 'HKCU:\' + $keyPath
    $shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Chepio Monitor.lnk'
    $dest = Join-Path ([IO.Path]::GetTempPath()) ('Chepio-Monitor-setup-test-' + [Guid]::NewGuid().ToString('N'))
}
if ((Test-Path ('HKLM:\'+$keyPath)) -or (Test-Path ('HKCU:\'+$keyPath)) -or (Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath $dest)) { throw 'Test requires a clean installation location and registration.' }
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
function Check-Startup([bool]$Expected) {
    if ($admin) {
        $task = Get-ScheduledTask -TaskPath $taskPath -TaskName $taskName -ErrorAction SilentlyContinue
        if ([bool]$task -ne $Expected) { throw 'Unexpected scheduled task state' }
        if ($Expected -and ($task.Principal.RunLevel -ne 'Highest' -or $task.Actions.Count -ne 1 -or
                $task.Actions[0].Execute -ne (Join-Path $dest 'ChepioMonitor.exe') -or
                $task.Actions[0].WorkingDirectory -ne $dest -or $task.Actions[0].Arguments -ne '--startup' -or
                $task.Triggers[0].CimClass.CimClassName -ne 'MSFT_TaskLogonTrigger' -or $task.Settings.Hidden)) { throw 'Unexpected logon task definition' }
    } else {
        $value = [Microsoft.Win32.Registry]::GetValue('HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run', 'Chepio Monitor', $null)
        if (($value -eq ('"' + $dest + '\ChepioMonitor.exe" --startup')) -ne $Expected) { throw 'Unexpected Run entry' }
    }
}
$app = Join-Path $dest 'ChepioMonitor.exe'
Check-Startup ($null -eq $savedPreference -or $savedPreference -ne 0)
Run-Package $app '--startup-disable'
Check-Startup $false
'PASS: offline install, registration, live hardware and disabling startup'
Run-Package $package ("/S /D=" + $dest)
Check-Startup $false
Run-Package $app '--startup-enable'
Check-Startup $true
'PASS: reinstall preserves disabled startup; enabling registers the correct launch'
$sentinel = Join-Path $dest 'test-user-file.txt'
Set-Content -LiteralPath $sentinel -Encoding ASCII -Value 'Preserve user files'
Run-Package (Join-Path $dest 'Uninstall.exe') '/S'
$limit = [DateTime]::UtcNow.AddSeconds(12)
while ((Test-Path -LiteralPath $reg) -and [DateTime]::UtcNow -lt $limit) { Start-Sleep -Milliseconds 100 }
if ((Test-Path -LiteralPath $reg) -or (Test-Path -LiteralPath $shortcut)) { throw 'Uninstall registration remained' }
Check-Startup $false
$remaining = @(Get-ChildItem -LiteralPath $dest -Force)
if ($remaining.Count -ne 1 -or $remaining[0].FullName -ne $sentinel) { throw 'Uninstall did not preserve exactly the unrelated file' }
Remove-Item -LiteralPath $sentinel
[IO.Directory]::Delete($dest, $false)
if ($null -eq $savedPreference) { Remove-ItemProperty -LiteralPath $prefKey -Name StartAtLogon -ErrorAction SilentlyContinue }
else { Set-ItemProperty -LiteralPath $prefKey -Name StartAtLogon -Value $savedPreference }
'PASS: uninstall, shortcuts and preservation of unrelated files'
