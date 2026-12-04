param([string]$AppPath, [string]$InstallerPath, [string]$UninstallerPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (!$AppPath) { $AppPath = Join-Path $root '.build\app\ChepioMonitor.exe' }
$reference = Join-Path $root '.build\branding\Monitor.ico'
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public static class MonitorIconCheck {
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern uint PrivateExtractIcons(string file,int index,int x,int y,out IntPtr icon,out uint id,uint count,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    static Bitmap Pixels(string file,int size) {
        IntPtr handle; uint id;
        if (PrivateExtractIcons(file,0,size,size,out handle,out id,1,0) != 1 || handle == IntPtr.Zero) throw new Exception("No Windows icon: " + file);
        try { using (var icon = Icon.FromHandle(handle)) return icon.ToBitmap(); }
        finally { DestroyIcon(handle); }
    }
    public static void Compare(string master,string actual,int size) {
        using (var a=Pixels(master,size)) using (var b=Pixels(actual,size)) {
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                var p=a.GetPixel(x,y); var q=b.GetPixel(x,y);
                if (p.A != q.A || (p.A != 0 && p.ToArgb() != q.ToArgb())) throw new Exception("Different icon at " + size + " px in " + actual);
            }
        }
    }
}
'@ -ReferencedAssemblies System.Drawing
foreach ($file in @($AppPath,$InstallerPath,$UninstallerPath) | Where-Object { $_ }) {
    $resolved = (Resolve-Path -LiteralPath $file).Path
    foreach ($size in @(16,20,24,32,40,48,64,128,256)) { [MonitorIconCheck]::Compare($reference,$resolved,$size) }
    Write-Output ("PASS: nine native icon sizes in " + [IO.Path]::GetFileName($file))
}
