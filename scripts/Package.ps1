[CmdletBinding()]
param([switch]$SkipInstaller,[switch]$SkipTests,[string]$IsccPath)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
$project=Join-Path $root 'src\ChronoDual.App\ChronoDual.App.csproj'
$tests=Join-Path $root 'tests\ChronoDual.Tests\ChronoDual.Tests.csproj'
$version=[string]([xml](Get-Content (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$stage=Join-Path $root 'build-out\lightweight'
$dist=Join-Path $root 'dist\lightweight'
function Dotnet([string[]]$Arguments) {
  & dotnet.exe @Arguments
  if($LASTEXITCODE -ne 0){throw "dotnet failed: $LASTEXITCODE ($($Arguments -join ' '))"}
}
function Find-Iscc {
  if($IsccPath){return (Resolve-Path -LiteralPath $IsccPath).Path}
  $cmd=Get-Command ISCC.exe -ErrorAction SilentlyContinue
  if($cmd){return $cmd.Source}
  foreach($base in @(${env:ProgramFiles(x86)},$env:ProgramFiles,$env:LOCALAPPDATA)){
    if(-not $base){continue}
    foreach($part in @('Inno Setup 6\ISCC.exe','Inno Setup 7\ISCC.exe','Programs\Inno Setup 6\ISCC.exe','Programs\Inno Setup 7\ISCC.exe')){
      $candidate=Join-Path $base $part
      if(Test-Path -LiteralPath $candidate -PathType Leaf){return $candidate}
    }
  }
  throw 'Inno Setup 6.4+ is required for Setup. Use -SkipInstaller for ZIP only.'
}
# Capture exact runtime-bearing NuGet dependencies only (reference assemblies are build-only).
function Copy-Notices {
  $assets=Get-Content -LiteralPath (Join-Path (Split-Path -Parent $project) 'obj\project.assets.json') -Raw | ConvertFrom-Json
  $targets=@($assets.targets.PSObject.Properties | Where-Object {$_.Name -in @('.NETFramework,Version=v4.8','net48')})
  if($targets.Count -ne 1){throw 'Expected net48 restore target not found.'}
  $roots=@($assets.packageFolders.PSObject.Properties.Name)
  foreach($entry in $targets[0].Value.PSObject.Properties){
    $item=$entry.Value
    if(-not ($item.PSObject.Properties.Name -contains 'type') -or $item.type -ne 'package' -or -not ($item.PSObject.Properties.Name -contains 'runtime')){continue}
    $runtimeFiles=@($item.runtime.PSObject.Properties.Name | Where-Object { $_ -notmatch '(^|/)_\._$' })
    if(-not ($runtimeFiles | Where-Object { Test-Path -LiteralPath (Join-Path $stage ([IO.Path]::GetFileName($_))) -PathType Leaf })){continue}
    $name,$ver=$entry.Name -split '/',2
    $folder=$null
    foreach($base in $roots){
      $candidate=Join-Path $base ($name.ToLowerInvariant()+'\'+$ver)
      if(Test-Path -LiteralPath $candidate -PathType Container){$folder=$candidate;break}
    }
    if(-not $folder){throw "Missing package $($entry.Name)."}
    $out=Join-Path $stage ("licenses\"+$name+'-'+$ver)
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $legal=@(Get-ChildItem -LiteralPath $folder -File | Where-Object {$_.Name -match '(?i)^(license|licen[cs]e|third[-_ ]?party[-_ ]?notices?|notice|copyright)(\.|$)'})
    if(-not ($legal | Where-Object {$_.Name -match '(?i)^licen[cs]e'})){

      $specs = @(Get-ChildItem -LiteralPath $folder -Filter '*.nuspec' -File)

      if($specs.Count -ne 1){
        throw "Expected one nuspec in $($entry.Name)"
      }

      [xml]$spec = Get-Content -LiteralPath $specs[0].FullName -Raw

      $lic = $spec.SelectSingleNode(
        "//*[local-name()='metadata']/*[local-name()='license']"
      )

      $copyright = $spec.SelectSingleNode(
        "//*[local-name()='metadata']/*[local-name()='copyright']"
      )

      if($null -eq $lic){
        throw "Missing license metadata: $($entry.Name)"
      }

      if($lic.GetAttribute('type') -ne 'expression' -or
         $lic.InnerText.Trim() -cne 'MIT'){
        throw "Unsupported license: $($entry.Name)"
      }

      if($null -eq $copyright -or
         [string]::IsNullOrWhiteSpace($copyright.InnerText)){
        throw "Missing copyright: $($entry.Name)"
      }

      $mit = @"
MIT License

$($copyright.InnerText.Trim())

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
"@

      [IO.File]::WriteAllText(
        (Join-Path $out 'LICENSE-MIT.txt'),
        $mit,
        [Text.UTF8Encoding]::new($false)
      )

      Write-Host "MIT license collected: $($entry.Name)"
    }
    foreach($f in $legal){Copy-Item -LiteralPath $f.FullName -Destination $out}
    Get-ChildItem -LiteralPath $folder -Filter '*.nuspec' -File | Copy-Item -Destination $out
  }
  if(-not (Test-Path -LiteralPath (Join-Path $stage 'licenses'))){throw 'No dependency notices collected.'}
}
Push-Location $root
try {
  if(-not $SkipTests){
    Dotnet @('build',$tests,'-c','Release','-f','net48')
    & (Join-Path $root 'tests\ChronoDual.Tests\bin\Release\net48\ChronoDual.Tests.exe')
    if($LASTEXITCODE -ne 0){throw 'Framework tests failed.'}
    Dotnet @('run','--project',$tests,'-c','Release','-f','net10.0')
  }
  if(-not $SkipInstaller){$compiler=Find-Iscc}
  foreach($folder in @($stage,$dist)){
    if(Test-Path -LiteralPath $folder){Remove-Item -LiteralPath $folder -Recurse -Force}
    New-Item -ItemType Directory -Path $folder -Force|Out-Null
  }
  Dotnet @('publish',$project,'-c','Release','-f','net48','--self-contained','false','-o',$stage)
  foreach($required in @('ChronoDual.exe','ChronoDual.exe.config','System.Text.Json.dll')){
    if(-not(Test-Path -LiteralPath (Join-Path $stage $required))){throw "Missing payload file: $required"}
  }
  if(Test-Path -LiteralPath (Join-Path $stage 'coreclr.dll')){throw 'Unexpected bundled modern runtime.'}
  foreach($file in @('LICENSE','README.md','README.fa.md','INSTALL.md','INSTALL.fa.md','THIRD-PARTY-NOTICES.md','CHANGELOG.md')){
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination $stage
  }
  Copy-Notices
  New-Item -ItemType Directory -Path (Join-Path $stage "docs") -Force | Out-Null
  foreach($file in @("TEST-REPORT.md","TEST-REPORT.fa.md")){Copy-Item -LiteralPath (Join-Path $root "docs\$file") -Destination (Join-Path $stage "docs")}
  Get-ChildItem -LiteralPath $stage -Recurse -File -Filter "*.pdb" | Remove-Item -Force
  $payloadBytes=(Get-ChildItem -LiteralPath $stage -Recurse -File | Measure-Object Length -Sum).Sum
  if($payloadBytes -ge 2MB){Write-Warning "Uncompressed distributable payload exceeds 2 MiB."}
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $portable=Join-Path $dist "ChronoDual-$version-Lightweight-Portable.zip"
  [System.IO.Compression.ZipFile]::CreateFromDirectory($stage,$portable,[System.IO.Compression.CompressionLevel]::Optimal,$false)
  $zip=[System.IO.Compression.ZipFile]::OpenRead($portable)
  try {
    $expected=@(Get-ChildItem -LiteralPath $stage -Recurse -File)
    if(@($zip.Entries | Where-Object {$_.Name}).Count -ne $expected.Count){throw 'Portable ZIP entry count mismatch.'}
    foreach($required in @('ChronoDual.exe','ChronoDual.exe.config','System.Text.Json.dll','LICENSE')){
      if(-not $zip.GetEntry($required)){throw "Portable ZIP missing $required"}
    }
    foreach($entry in $zip.Entries){
      if($entry.Name -and $entry.FullName -match '(?i)\.pdb$'){throw 'Debug symbols unexpectedly packaged.'}
    }
  }finally{$zip.Dispose()}
  if(-not $SkipInstaller){
    & $compiler (Join-Path $root 'installer\ChronoDual.Lightweight.iss')
    if($LASTEXITCODE -ne 0){throw "ISCC failed ($LASTEXITCODE)"}
    if(-not (Test-Path -LiteralPath (Join-Path $dist "ChronoDual-$version-Lightweight-Setup.exe"))){throw 'Missing Setup output.'}
  }
  $sizes=@(Get-ChildItem -LiteralPath $dist -File | Sort-Object Name | ForEach-Object{
    if($_.Length -ge 2MB){Write-Warning "Size target not met: $($_.Name)"}
    "$($_.Name) = $($_.Length) bytes ($([math]::Round($_.Length/1MB,3)) MiB)"
  })
  $info=@("version=$version","target=net48 AnyCPU (x64/ARM64)","sdk=$(& dotnet.exe --version)","utc=$([DateTime]::UtcNow.ToString('o'))","payloadBytes=$payloadBytes","installerBuilt=$(-not $SkipInstaller)")+$sizes
  if(-not $SkipInstaller){$info+="inno=$((Get-Item -LiteralPath $compiler).VersionInfo.FileVersion)"}
  if($env:GITHUB_SHA){$info+="commit=$env:GITHUB_SHA"}
  [IO.File]::WriteAllLines((Join-Path $dist 'BUILD-INFO-lightweight.txt'),[string[]]$info,[Text.UTF8Encoding]::new($false))
  $hashes=@(Get-ChildItem -LiteralPath $dist -File|Sort-Object Name|ForEach-Object{"$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"})
  [IO.File]::WriteAllLines((Join-Path $dist 'SHA256SUMS-lightweight.txt'),[string[]]$hashes,[Text.UTF8Encoding]::new($false))
  foreach($line in $hashes){$a=$line -split '  ',2;if((Get-FileHash -LiteralPath (Join-Path $dist $a[1]) -Algorithm SHA256).Hash -ne $a[0]){throw 'Checksum disagreement'}}
  $sizes | Write-Host
  Write-Host "Packages: $dist"
}finally{Pop-Location}
