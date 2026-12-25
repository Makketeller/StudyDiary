# Builds the Windows library that draws molecules (indigo.dll) so that it needs nothing the user
# would have to install, and puts it where the build takes the library from.
#
# The one in the Indigo.Net package needs MSVCP140.dll and VCRUNTIME140.dll, which a fresh Windows
# does not have. This is the same source with one setting more, which puts that runtime inside the
# library, as build-ratex.ps1 does for formulas. Run "dotnet restore" first. A new Indigo version
# needs the pin below looked up again, and the script stops until it is.
#
# The build takes over ten minutes. With -Kept, a finished library at that path is used as it is, and
# a newly built one is also saved there. release.yml keeps that file for as long as this script is
# the same.
param([string]$Kept)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$packageVersion = '1.49.0'
$source = '92d28219c161c7d0dc9a71d714aad4247e8345e4' # epam/Indigo, its tag indigo-1.49.0

$packages = $env:NUGET_PACKAGES ? $env:NUGET_PACKAGES : (Join-Path $HOME '.nuget/packages')
$library = Join-Path $packages "indigo.net/$packageVersion/runtimes/win-x64/native/indigo.dll"
$used = dotnet list src/StudyDiary.App package --format json | ConvertFrom-Json
if (!($used.projects.frameworks.topLevelPackages | Where-Object { $_.id -eq 'Indigo.Net' -and $_.resolvedVersion -eq $packageVersion })) {
    throw "The app does not use Indigo.Net $packageVersion. Look up the pin in this script again."
}

if ($Kept) { $Kept = [IO.Path]::GetFullPath($Kept, $PWD) }
if ($Kept -and (Test-Path $Kept)) {
    $built = $Kept
    Write-Host "Using the library built earlier"
} else {
    # Fetched by commit, which is a hash of everything in it.
    $work = Join-Path ([IO.Path]::GetTempPath()) "indigo-$([Guid]::NewGuid())"
    git init --quiet $work
    git -C $work config core.longpaths true
    git -C $work fetch --quiet --depth 1 'https://github.com/epam/Indigo' $source
    git -C $work checkout --quiet FETCH_HEAD
    # Its version comes from the name of the tag.
    git -C $work tag "indigo-$packageVersion"

    # The policy is what makes CMake heed the runtime setting in projects older than it.
    cmake -S $work -B "$work/build" -A x64 `
        -DCMAKE_POLICY_DEFAULT_CMP0091=NEW -DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded `
        -DENABLE_TESTS=OFF -DBUILD_INDIGO_WRAPPERS=OFF -DBUILD_INDIGO_UTILS=OFF -DBUILD_BINGO=OFF -DBUILD_BINGO_ELASTIC=OFF
    cmake --build "$work/build" --config Release --target indigo --parallel

    $built = "$work/build/bin/indigo.dll"
}

$bytes = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($built))
if ($bytes -match '(?i)(vcruntime|msvcp)\d+(_\d+)?\.dll|api-ms-win-crt') {
    throw "The library still needs $($Matches[0])."
}
if ($Kept -and $built -ne $Kept) {
    New-Item -ItemType Directory -Force (Split-Path $Kept) | Out-Null
    Copy-Item $built $Kept
}
Copy-Item $built $library -Force
Write-Host "Replaced $library"
