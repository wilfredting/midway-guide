# Run a fresh full test pass, then package only the verified binary, player
# documentation and the generated recipe audit. Never archive the profile.
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'build.ps1')
$root=Split-Path $PSScriptRoot
$source=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'GuideVersion.cs')
if($source -notmatch 'const string Number = "(\d+\.\d+\.\d+)"'){throw 'Invalid guide version.'}
$version=$Matches[1]
$exe="Midway Guide $version.exe"
$path=Join-Path $root $exe
$sha=(Get-FileHash -LiteralPath $path).Hash
$report=Get-Content -LiteralPath (Join-Path $root "Guide data\$version-report.txt")
if($report[1] -ne "Executable SHA-256  $sha" -or $report[-1] -notmatch ' ms +PASS$'){
    throw 'The release report does not match the executable.'
}
$out=Join-Path $root "Release\v$version"
[IO.Directory]::CreateDirectory($out) | Out-Null
$base="Midway-Guide-$version-win-x64"
$portable=Join-Path $out "$base.exe"
Copy-Item -LiteralPath $path -Destination $portable
if((Get-FileHash -LiteralPath $portable).Hash -ne $sha){throw 'The executable changed while packaging.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$zip=Join-Path $out "$base.zip"
$stream=[IO.File]::Open($zip,[IO.FileMode]::Create)
try {
    $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$portable,$exe) | Out-Null
        foreach($name in @('LICENSE','THIRD-PARTY-NOTICES.md','START HERE.md','VISION.md','DESIGN.md','GLOSSARY.md','docs/adr/0001-keep-live-guidance-external.md','docs/video-review.md','Guide data/Recipe audit.csv')){
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Join-Path $root $name),$name) | Out-Null
        }
    }finally{$archive.Dispose()}
}finally{$stream.Dispose()}
$sumPath=Join-Path $out 'SHA256SUMS.txt'
@($portable,$zip) | ForEach-Object {
    (Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($_)
} | Set-Content -LiteralPath $sumPath -Encoding ASCII
Write-Output "Windows files ready at $out"
Get-Content -LiteralPath $sumPath
