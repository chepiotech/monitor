$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$cache = Join-Path $repoRoot '.build\upstream'
New-Item -ItemType Directory -Force -Path $cache | Out-Null

function Get-VerifiedFile([string]$Name, [string]$Url, [string]$Hash) {
    $target = Join-Path $cache $Name
    if ((Test-Path -LiteralPath $target) -and (Get-FileHash $target).Hash -eq $Hash) { return $target }
    $partial = Join-Path $cache ([Guid]::NewGuid().ToString() + '.download')
    try {
        & curl.exe --fail --location --silent --show-error --retry 2 --max-time 180 --output $partial $Url
        if ($LASTEXITCODE -or (Get-FileHash $partial).Hash -ne $Hash) { throw "Download or checksum failed for $Name" }
        Move-Item -LiteralPath $partial -Destination $target -Force
    } finally { if (Test-Path -LiteralPath $partial) { Remove-Item -LiteralPath $partial } }
    return $target
}

function Copy-SensorLibraries([string]$Destination) {
    $archive = Get-VerifiedFile 'lhm.zip' 'https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip' '086d9f1b5a99e643edc2cfaaac16051685b551e4c5ac0b32a57c58c0e529c001'
    $source = Join-Path $cache 'lhm'
    Expand-Archive -LiteralPath $archive -DestinationPath $source -Force
    $pending = New-Object 'System.Collections.Generic.Queue[string]'
    $seen = @{}
    $pending.Enqueue('LibreHardwareMonitorLib')
    while ($pending.Count -gt 0) {
        $name = $pending.Dequeue()
        if ($seen.ContainsKey($name)) { continue }
        $seen[$name] = $true
        $path = Join-Path $source ($name + '.dll')
        if (!(Test-Path -LiteralPath $path)) { continue }
        Copy-Item -LiteralPath $path -Destination $Destination -Force
        $assembly = [Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($path))
        foreach ($ref in $assembly.GetReferencedAssemblies()) { $pending.Enqueue($ref.Name) }
    }
    Copy-Item -LiteralPath (Join-Path $source 'LibreHardwareMonitor.exe.config') -Destination (Join-Path $Destination 'ChepioMonitor.exe.config') -Force
}
