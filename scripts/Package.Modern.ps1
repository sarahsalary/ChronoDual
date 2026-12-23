[CmdletBinding()]
param(
    [ValidateSet('win-x64','win-arm64')][string]$Rid = 'win-x64',
    [switch]$SkipInstaller,
    [switch]$SkipTests,
    [string]$IsccPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\ChronoDual.App\ChronoDual.App.csproj'
$testProject = Join-Path $root 'tests\ChronoDual.Tests\ChronoDual.Tests.csproj'
[xml]$xml = Get-Content -LiteralPath $project -Raw
$version = [string]([xml](Get-Content (Join-Path $root "Directory.Build.props") -Raw)).Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a numeric project Version (major.minor.patch).' }
$stage = Join-Path $root "build-out\$Rid"
$dist = Join-Path $root "dist\$Rid"
$self = Join-Path $stage 'self-contained'
$lite = Join-Path $stage 'lite'

function Invoke-Dotnet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed ($LASTEXITCODE): $($Arguments -join ' ')" }
}

function Find-Iscc {
    if ($IsccPath) {
        if (-not (Test-Path -LiteralPath $IsccPath -PathType Leaf)) { throw "ISCC not found: $IsccPath" }
        return (Resolve-Path -LiteralPath $IsccPath).Path
    }
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    foreach ($base in @(${env:ProgramFiles(x86)}, $env:ProgramFiles, $env:LOCALAPPDATA)) {
        if (-not $base) { continue }
        foreach ($relative in @('Inno Setup 6\ISCC.exe','Inno Setup 7\ISCC.exe','Programs\Inno Setup 6\ISCC.exe','Programs\Inno Setup 7\ISCC.exe')) {
            $candidate = Join-Path $base $relative
            if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
        }
    }
    throw 'Install Inno Setup 6.4+ or use -IsccPath. For ZIP packages only use -SkipInstaller.'
}

function Add-CommonFiles([string]$Destination) {
    foreach ($name in @('LICENSE','README.md','README.fa.md','INSTALL.md','INSTALL.fa.md','THIRD-PARTY-NOTICES.md','CHANGELOG.md')) {
        Copy-Item -LiteralPath (Join-Path $root $name) -Destination $Destination
    }
    $docs=Join-Path $Destination 'docs'
    New-Item -ItemType Directory -Path $docs -Force | Out-Null
    foreach($name in @('TEST-REPORT.md','TEST-REPORT.fa.md')){
        Copy-Item -LiteralPath (Join-Path $root "docs\$name") -Destination $docs
    }
}

# Exact runtime versions are taken from the published dependency manifest;
# never substitute an unrelated SDK/runtime's legal files.
function Add-RuntimeNotices([string]$Destination) {
    $deps = Get-Content -LiteralPath (Join-Path $Destination 'ChronoDual.deps.json') -Raw | ConvertFrom-Json
    $assetsPath = Join-Path (Split-Path -Parent $project) 'obj\project.assets.json'
    $assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
    $packageRoots = @($assets.packageFolders.PSObject.Properties.Name)
    $found = @()
    foreach ($lib in $deps.libraries.PSObject.Properties.Name) {
        if ($lib -notmatch '^runtimepack\.(Microsoft\.(NETCore|WindowsDesktop)\.App\.Runtime\.[^/]+)/([^/]+)$') { continue }
        $id = $Matches[1]; $runtimeVersion = $Matches[3]
        $pack = $null
        foreach ($packageRoot in $packageRoots) {
            $candidate = Join-Path $packageRoot ($id.ToLowerInvariant() + '\' + $runtimeVersion)
            if (Test-Path -LiteralPath $candidate -PathType Container) { $pack = $candidate; break }
        }
        if (-not $pack) { throw "Cannot find exact runtime pack $id/$runtimeVersion in restore cache." }
        $target = Join-Path $Destination ("licenses\" + $id + '-' + $runtimeVersion)
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        foreach ($name in @('LICENSE.TXT','THIRD-PARTY-NOTICES.TXT')) {
            $source = Join-Path $pack $name
            if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
                throw "Required legal file missing: $source. Inspect the exact package before distributing."
            }
            Copy-Item -LiteralPath $source -Destination $target
        }
        $found += $id
    }
    foreach ($required in @("Microsoft.NETCore.App.Runtime.$Rid","Microsoft.WindowsDesktop.App.Runtime.$Rid")) {
        if ($found -notcontains $required) { throw "Runtime pack $required not found in published deps. Check packaging before release." }
    }
}

function Assert-Payload([string]$Directory,[bool]$SelfContained) {
    $exe = Join-Path $Directory 'ChronoDual.exe'
    $reader = [System.IO.BinaryReader]::new([System.IO.File]::OpenRead($exe))
    try {
        if ($reader.ReadUInt16() -ne 0x5A4D) { throw "Invalid PE file: $exe" }
        $reader.BaseStream.Position = 0x3C
        $reader.BaseStream.Position = $reader.ReadInt32()
        if ($reader.ReadUInt32() -ne 0x4550) { throw "Invalid PE header: $exe" }
        $machine = $reader.ReadUInt16()
        $expected = if ($Rid -eq 'win-arm64') { 0xAA64 } else { 0x8664 }
        if ($machine -ne $expected) { throw "Unexpected executable architecture: $machine" }
    } finally { $reader.Dispose() }
    $hasRuntime = Test-Path -LiteralPath (Join-Path $Directory 'coreclr.dll')
    if ($hasRuntime -ne $SelfContained) { throw "Incorrect runtime payload: $Directory" }
    if ($SelfContained -and -not (Test-Path -LiteralPath (Join-Path $Directory 'PresentationFramework.dll'))) {
        throw 'WPF runtime missing from self-contained package.'
    }
}

function New-Zip([string]$Directory,[string]$File) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($Directory,$File,[System.IO.Compression.CompressionLevel]::Optimal,$false)
}

Push-Location $root
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET 10 SDK.' }
    $sdk = (& dotnet --version)
    if ($LASTEXITCODE -ne 0 -or $sdk -notmatch '^10\.0\.') { throw 'A .NET 10 SDK is required (see BUILD.md).' }
    if (-not $SkipTests) { Invoke-Dotnet @('run','--project',$testProject,'-c','Release','-f','net10.0') }
    if (-not $SkipInstaller) { $compiler = Find-Iscc }
    # Clean only our fixed RID-specific output folders, never user data.
    foreach ($folder in @($stage,$dist)) {
        if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
    }
    # Full publish folder intentionally retained: WPF is not trimmed, and notices stay visible.
    Invoke-Dotnet @('publish',$project,'-c','Release','-f','net10.0-windows','-r',$Rid,'--self-contained','true','-p:PublishSingleFile=false','-p:PublishTrimmed=false','-o',$self)
    if (-not (Test-Path -LiteralPath (Join-Path $self 'ChronoDual.exe'))) { throw 'Self-contained executable missing.' }
    Add-CommonFiles $self
    Add-RuntimeNotices $self
    Assert-Payload $self $true
    Invoke-Dotnet @('publish',$project,'-c','Release','-f','net10.0-windows','-r',$Rid,'--self-contained','false','-p:PublishSingleFile=false','-p:PublishTrimmed=false','-o',$lite)
    if (-not (Test-Path -LiteralPath (Join-Path $lite 'ChronoDual.exe'))) { throw 'Lite executable missing.' }
    Add-CommonFiles $lite
    Copy-Item -LiteralPath (Join-Path $self "licenses") -Destination $lite -Recurse
    Assert-Payload $lite $false
    New-Zip $self (Join-Path $dist "ChronoDual-$version-Portable-$Rid.zip")
    New-Zip $lite (Join-Path $dist "ChronoDual-$version-Lite-$Rid.zip")
    if (-not $SkipInstaller) {
        $iss = Join-Path $root 'installer\ChronoDual.Modern.iss'
        $arguments = @()
        if ($Rid -eq 'win-arm64') { $arguments += '/DTargetArm64' }
        $arguments += $iss
        & $compiler @arguments
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed ($LASTEXITCODE)." }
        if (-not (Test-Path -LiteralPath (Join-Path $dist "ChronoDual-$version-Setup-$Rid.exe"))) { throw 'Expected installer missing.' }
    }
    $buildInfo = @("version=$version", "rid=$Rid", "sdk=$sdk", "utc=$([DateTime]::UtcNow.ToString('o'))", "installerBuilt=$(-not $SkipInstaller)")
    if (-not $SkipInstaller) { $buildInfo += "inno=$((Get-Item -LiteralPath $compiler).VersionInfo.FileVersion)" }
    if ($env:GITHUB_SHA) { $buildInfo += "commit=$env:GITHUB_SHA" }
    [System.IO.File]::WriteAllLines((Join-Path $dist "BUILD-INFO-$Rid.txt"),[string[]]$buildInfo,[System.Text.UTF8Encoding]::new($false))
    $entries = @(Get-ChildItem -LiteralPath $dist -File | Sort-Object Name | ForEach-Object {
        $hash = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $($_.Name)"
    })
    $checksumFile = Join-Path $dist "SHA256SUMS-$Rid.txt"
    [System.IO.File]::WriteAllLines($checksumFile,[string[]]$entries,[System.Text.UTF8Encoding]::new($false))
    # Verify generated hashes before any CI upload.
    foreach ($entry in $entries) {
        $parts = $entry -split '  ',2
        if ((Get-FileHash -LiteralPath (Join-Path $dist $parts[1]) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $parts[0]) { throw 'Checksum mismatch.' }
    }
    Write-Host "Packages and SHA-256 manifest: $dist"
} finally { Pop-Location }
