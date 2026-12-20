param(
    [string]$Target,
    [switch]$TestOnly,
    [switch]$Developer
)
$ErrorActionPreference='Stop'
$versionSource=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'GuideVersion.cs')
if($versionSource -notmatch 'const string Number = "(\d+\.\d+\.\d+)"'){throw 'Invalid guide version.'}
$version=$Matches[1]
$releasePath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\Midway Guide $version.exe"))
if($Developer -and ($Target -or $TestOnly)){throw 'Developer builds always use their own output folder and strategy tests.'}
if(!$Target){$Target=$releasePath}
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("System.dll","System.Runtime.dll","System.Runtime.InteropServices.dll","System.Core.dll","System.Drawing.dll","System.Windows.Forms.dll","System.Runtime.Serialization.dll","System.Web.Extensions.dll","System.Xml.dll","System.Runtime.WindowsRuntime.dll","System.Runtime.InteropServices.WindowsRuntime.dll") | ForEach-Object {"/r:$fx\$_"}
$refs+=@("Foundation","Media","Graphics","Storage","Globalization") | ForEach-Object {"/r:$env:WINDIR\System32\WinMetadata\Windows.$_.winmd"}
$refs+="/r:$fx\System.IO.Compression.dll"
$assets = @('antiques.tsv','combinations.tsv','cosmetics.tsv','facts.tsv','regular.tsv','tier4.gz','routes.tsv','screenshots.sha256','strategy.tsv') | ForEach-Object {
    $path = Join-Path $PSScriptRoot "Data\$_"
    "/res:$path,$_"
}
$assets+=@('LICENSE','THIRD-PARTY-NOTICES.md') | ForEach-Object {
    $path = Join-Path $PSScriptRoot "..\$_"
    "/res:$path,$_"
}
# Native icon for Explorer and shortcuts, managed icon family for WinForms.
$icon=Join-Path $PSScriptRoot 'Midway.ico'
$assets+="/res:$icon,Midway.Midway.ico"
$files=(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs').FullName

# Both default and custom targets use the same release checks. Compile away
# from the running program and keep test profiles separate from live data.
$destination=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Target)
$stage=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\work\regression'))
$fixtures=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Guide data\Regression'))
$candidate=Join-Path $stage 'candidate.exe'
$report=Join-Path $stage 'report.txt'
$publishedReport=Join-Path $PSScriptRoot "..\Guide data\$version-report.txt"
if($Developer){
    $stage=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\build'))
    $candidate=Join-Path $stage "Midway Guide $version-dev.exe"
    $report=Join-Path $stage 'report.txt'
}
$manifest=Join-Path $PSScriptRoot 'Data\screenshots.sha256'
$count=@(Get-Content -LiteralPath $manifest | Where-Object { $_.Trim().Length -gt 0 }).Count
if($count -lt 41){throw 'The historical screenshot list is incomplete.'}
if([IO.Path]::GetExtension($destination) -ne '.exe' -or $destination.StartsWith($stage+'\',[StringComparison]::OrdinalIgnoreCase)){
    throw 'The release target must be an executable outside the staging folder.'
}
[IO.Directory]::CreateDirectory($stage) | Out-Null
$lock=[IO.File]::Open((Join-Path $stage 'build.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::Write,[IO.FileShare]::None)
try {
    [IO.File]::WriteAllText($report,'Build started')
    & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /unsafe "/win32icon:$icon" "/out:$candidate" $refs $assets $files
    if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
    if([Diagnostics.FileVersionInfo]::GetVersionInfo($candidate).ProductVersion -ne $version){throw 'Version mismatch.'}
    if($Developer){
        [IO.Directory]::CreateDirectory((Join-Path $stage 'check')) | Out-Null
        & $candidate --test --strategy | Out-Null
        if($LASTEXITCODE -ne 0 -or (Get-Content -LiteralPath $report -Tail 1) -notmatch ' ms +PASS$'){
            throw "Strategy tests failed. See $report"
        }
        Write-Output "Strategy tests passed for $candidate. Private screenshot tests were skipped."
        return
    }
    $digest=(Get-FileHash -LiteralPath $candidate -Algorithm SHA256).Hash
    Write-Output "Checking $count reference screenshots and the built-in tests..."
    & $candidate --test --regression-root $fixtures --screen-regions (Join-Path $PSScriptRoot 'Fixtures') | Out-Null
    $exitCode=$LASTEXITCODE
    $result=Get-Content -LiteralPath $report -Encoding UTF8
    if($exitCode -ne 0 -or $result[-1] -notmatch ' ms +PASS$' -or
        !($result -match " ms +Screenshot regression passed for $count originals$")){
        $result | Select-Object -Last 20 | Write-Output
        throw "Tests failed. No release was installed. See $report"
    }
    if((Get-FileHash -LiteralPath $candidate -Algorithm SHA256).Hash -ne $digest){throw 'The tested executable changed.'}
    Write-Output "Passed all $count reference screenshots and built-in tests. Report at $report"
    if($TestOnly){return}

    # The checks above must finish before the destination is ever touched.
    # Stage beside the destination so replacement stays atomic on other drives.
    $incoming=$destination+'.'+[Guid]::NewGuid().ToString('N')+'.tmp'
    [IO.File]::Copy($candidate,$incoming,$false)
    if((Get-FileHash -LiteralPath $incoming -Algorithm SHA256).Hash -ne $digest){throw 'Failed to stage the tested build.'}
    if([IO.File]::Exists($destination)){
        if($destination -eq [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Midway Guide v2.exe'))){
            [IO.File]::Copy($destination,(Join-Path $stage 'previous.exe'),$true)
        }
        [IO.File]::Replace($incoming,$destination,[NullString]::Value)
    }else{
        [IO.File]::Move($incoming,$destination)
    }
    if($destination -eq $releasePath){
        @("Midway Guide  |  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss K')","Executable SHA-256  $digest","") + $result |
            Set-Content -LiteralPath $publishedReport -Encoding UTF8
        [IO.File]::Copy((Join-Path $stage 'check\recipe-audit.csv'),(Join-Path (Split-Path $publishedReport) 'Recipe audit.csv'),$true)
    }
    Write-Output "Installed tested executable at $destination"
}finally{
    $lock.Dispose()
}
