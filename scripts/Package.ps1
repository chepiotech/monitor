$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Dependencies.ps1')
$stage = Join-Path $repoRoot '.build\app'
$art = Join-Path $repoRoot '.build\branding'
$dist = Join-Path $repoRoot 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$nsis = Get-VerifiedFile 'nsis.zip' 'https://github.com/tauri-apps/binary-releases/releases/download/nsis-3.11/nsis-3.11.zip' 'c7d27f780ddb6cffb4730138cd1591e841f4b7edb155856901cdf5f214394fa1'
Expand-Archive -LiteralPath $nsis -DestinationPath $cache -Force

$archives = @(
    @('PawnIO.Modules-0.1.6.zip','https://codeload.github.com/namazso/PawnIO.Modules/zip/refs/tags/0.1.6','665b2f7a028f8a317bc35cd6fbf64986115909239019ff2d30d19260d7dd0982'),
    @('LibreHardwareMonitor-0.9.6-source.zip','https://codeload.github.com/LibreHardwareMonitor/LibreHardwareMonitor/zip/3d331e3370efb858411f19511373eff65a218701','5a83ee3f504a85efb6afee4112447e60caca1b7ec2e2d71f4651570b8b9b4230'),
    @('BlackSharp-source.zip','https://codeload.github.com/Blacktempel/BlackSharp/zip/c70b735c6cec123ee8a046ac4a0bc6c606f52cf0','ab50d38c8cfec1cc041d924730bc417b6d9c81b5b0ff542572a03ad9163cdc1e'),
    @('DiskInfoToolkit-source.zip','https://codeload.github.com/Blacktempel/DiskInfoToolkit/zip/25319eae5781e75bcf141e844ceab2afe94d40ea','2df4f067370fc3bb338ce60bdee12879c67ee5377d72e6cc8d79167001039102'),
    @('RAMSPDToolkit-source.zip','https://codeload.github.com/Blacktempel/RAMSPDToolkit/zip/3b47b960e0830fef344624ad5e389675d5f0a1ce','a1a0b3c3e94fea2d88a70abb74a08776a7602866b1e2d6ea6c3ab262dda925ba')
)
$runtime = @('ChepioMonitor.exe','ChepioMonitor.exe.config','monitor_core.dll','PresentMon.exe','LibreHardwareMonitorLib.dll',
    'HidSharp.dll','BlackSharp.Core.dll','DiskInfoToolkit.dll','RAMSPDToolkit-NDD.dll','System.Buffers.dll',
    'System.Memory.dll','System.Numerics.Vectors.dll','System.Runtime.CompilerServices.Unsafe.dll')
$groups = [ordered]@{
    '' = @($runtime | ForEach-Object { (Get-Item -LiteralPath (Join-Path $stage $_)).FullName }) + @((Join-Path $repoRoot 'README.md'))
    'third-party' = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot 'third-party') -File | Sort-Object Name | Select-Object -ExpandProperty FullName)
    'sources' = @(foreach ($a in $archives) { Get-VerifiedFile $a[0] $a[1] $a[2] })
    'docs' = @('user-guide.md','sensors.md','build.md','verification.md','development.md','release-notes.md') | ForEach-Object { (Get-Item -LiteralPath (Join-Path $repoRoot ('docs\' + $_))).FullName }
    'docs\decisions' = @('0001-windows-telemetry.md','0002-start-at-sign-in.md') | ForEach-Object { Join-Path $repoRoot ('docs\decisions\' + $_) }
}
$install = New-Object 'System.Collections.Generic.List[string]'
$uninstall = New-Object 'System.Collections.Generic.List[string]'
$install.Add('!macro InstallPayload')
$uninstall.Add('!macro UninstallPayload')
foreach ($key in $groups.Keys) {
    $folder = '$INSTDIR'
    if ($key) { $folder += '\' + $key }
    $install.Add(('SetOutPath "{0}"' -f $folder))
    foreach ($path in $groups[$key]) {
        $install.Add(('File "{0}"' -f $path.Replace('$','$$')))
        $uninstall.Add(('Delete "{0}\{1}"' -f $folder, [IO.Path]::GetFileName($path)))
    }
}
foreach ($key in $groups.Keys | Where-Object { $_ } | Sort-Object Length -Descending) {
    $uninstall.Add(('RMDir "$INSTDIR\{0}"' -f $key))
}
$include = Join-Path $repoRoot '.build\payload.nsh'
@($install) + @('!macroend') + @($uninstall) + @('!macroend') | Set-Content -Encoding UTF8 -LiteralPath $include
$version = (Get-Item -LiteralPath (Join-Path $stage 'ChepioMonitor.exe')).VersionInfo.FileVersion -replace '\.0$',''
$output = Join-Path $dist ("ChepioMonitor-$version-windows-x64-setup.exe")
& (Join-Path $cache 'nsis-3.11\makensis.exe') /V2 /INPUTCHARSET UTF8 ("/DART=" + $art) ("/DMANIFEST=" + $include) ("/DOUTPUT=" + $output) (Join-Path $repoRoot 'installer\Monitor.nsi')
if ($LASTEXITCODE -or !(Test-Path -LiteralPath $output)) { throw 'NSIS packaging failed' }
((Get-FileHash $output).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($output)) | Set-Content -Encoding ASCII -LiteralPath ($output + '.sha256')
Write-Output $output
