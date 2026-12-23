[CmdletBinding()]
param(
    [ValidateRange(5,300)][int]$Seconds=30,
    [switch]$NoReuse,
    [switch]$Extended
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
$exe=Join-Path $root 'publish\lightweight\ChronoDual.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Run build.cmd first.'}
if(Get-Process ChronoDual -ErrorAction SilentlyContinue){throw 'Exit ChronoDual via Tray before testing.'}
# GetGuiResources measures actual GDI/USER object counts separately from general Handles.
if(-not ('ChronoDual.Measure.Native' -as [type])){
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace ChronoDual.Measure {
    public static class Native {
        [DllImport("user32.dll", SetLastError=true)]
        public static extern uint GetGuiResources(IntPtr handle,uint flags);
    }
}
'@
}
$mode=if($NoReuse){'ImmediateClose'}else{'Cached120s'}
$arguments=@('--background')
if($NoReuse){$arguments+='--no-reuse'}
$version=(Get-Item -LiteralPath $exe).VersionInfo.FileVersion
$path=Join-Path $root ("publish\performance-"+$mode+".csv")
$p=Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
$results=@()
function Sample([string]$State){
    $p.Refresh()
    if($p.HasExited){throw "ChronoDual exited before $State."}
    $cpu0=$p.TotalProcessorTime.TotalSeconds
    $watch=[Diagnostics.Stopwatch]::StartNew()
    Start-Sleep -Seconds $Seconds
    $p.Refresh()
    if($p.HasExited){throw "ChronoDual exited during $State."}
    $cpu1=$p.TotalProcessorTime.TotalSeconds
    $elapsed=$watch.Elapsed.TotalSeconds
    [PSCustomObject]@{
        State=$State
        Seconds=[math]::Round($elapsed,2)
        WorkingSet_MiB=[math]::Round($p.WorkingSet64/1MB,2)
        Private_MiB=[math]::Round($p.PrivateMemorySize64/1MB,2)
        CPU_Percent=[math]::Round(100*($cpu1-$cpu0)/$elapsed/[Environment]::ProcessorCount,4)
        Handles=$p.HandleCount
        Threads=$p.Threads.Count
        GDI=[ChronoDual.Measure.Native]::GetGuiResources($p.Handle,0)
        USER=[ChronoDual.Measure.Native]::GetGuiResources($p.Handle,1)
        Mode=$mode
        Version=$version
        Utc=[DateTime]::UtcNow.ToString('o')
    }
}
function Record([string]$State){
    $row=Sample $State
    $script:results+= $row
    # Persist incrementally; an interrupted run retains completed rows.
    $script:results | Export-Csv -NoTypeInformation -Encoding UTF8 -Path $path
    $row | Format-Table State,Seconds,WorkingSet_MiB,Private_MiB,CPU_Percent,Handles,Threads,GDI,USER -AutoSize | Out-Host
}
try {
    Write-Host "Mode: $mode. Sampling uses normalized machine CPU, not one core. No forced GC or trimming."
    Write-Host 'Cold tray: do not open the calendar. Waiting for startup to settle (60s).'
    Start-Sleep -Seconds 60
    Record 'Cold tray'
    Read-Host 'Press ENTER, then immediately open Calendar with the tray icon. Keep it open until the next prompt' | Out-Null
    Start-Sleep -Seconds 8
    Record 'Open (verify popup stayed open)'
    Read-Host 'Dismiss the calendar; press ENTER. Waiting 60 seconds' | Out-Null
    Start-Sleep -Seconds 60
    Record 'Warm tray 60s'
    Read-Host 'Open/dismiss 20 times (pause about one second per action), then leave closed and press ENTER' | Out-Null
    Start-Sleep -Seconds 60
    Record 'Warm tray after 20 cycles'
    Write-Host 'Leave closed for 180 seconds (beyond the 120s cache expiry + 30s timer interval).'
    Start-Sleep -Seconds 180
    Record 'Idle after expiry'
    if($Extended){
        Read-Host 'Open/dismiss another 20 times, then leave closed and press ENTER' | Out-Null
        Start-Sleep -Seconds 60
        Record 'Warm tray after 40 cycles'
        Start-Sleep -Seconds 180
        Record 'Idle after 40 cycles'
    }
    $results | Format-Table State,Seconds,WorkingSet_MiB,Private_MiB,CPU_Percent,Handles,Threads,GDI,USER -AutoSize
    Write-Host "Saved: $path. Exit the app via Tray when done. A single sample is not a leak proof."
}finally{
    # Release the observer's process handle; do not terminate the user application.
    $p.Dispose()
}
