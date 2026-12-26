# Builds the formula engine's Windows library (ratex_ffi.dll) so that it needs nothing the user
# would have to install, and puts it where the build takes the library from.
#
# The one in the RaTeX package needs VCRUNTIME140.dll, which a fresh Windows does not have. This is
# the same source, the same dependencies and the same compiler, with one switch more: "crt-static"
# puts that runtime inside the library. Run "dotnet restore" first. A new RaTeX version needs the
# three pins below looked up again, and the script stops until they are.
#
# Building takes over a minute. -Kept works as in build-indigo.ps1: a finished library at that path is
# used as it is, and a newly built one is also saved there.
param([string]$Kept)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$packageVersion = '1.0.0'
$bindings = '239c941e410212a6c7a4ee82a8f5fdf56af7e19a' # Sylinko/RaTeX.Net, which the package was made from
$engine = '28fa5a7c800172af00043270c0acc85bd0c60155'   # erweixin/RaTeX, from build/native.json there
$rust = '1.98.1'                                        # from the same file

$packages = $env:NUGET_PACKAGES ? $env:NUGET_PACKAGES : (Join-Path $HOME '.nuget/packages')
$package = Join-Path $packages "ratex/$packageVersion"
$library = Join-Path $package 'runtimes/win-x64/native/ratex_ffi.dll'
if (!(Select-String -Path (Join-Path $package 'ratex.nuspec') -SimpleMatch $bindings -Quiet)) {
    throw "The RaTeX $packageVersion package was not made from $bindings."
}
$used = dotnet list src/StudyDiary.App package --include-transitive --format json | ConvertFrom-Json
if (!($used.projects.frameworks.transitivePackages | Where-Object { $_.id -eq 'RaTeX' -and $_.resolvedVersion -eq $packageVersion })) {
    throw "The app does not use RaTeX $packageVersion. Look up the pins in this script again."
}

# Fetched by commit, which is a hash of everything in it.
function Get-Commit($repository, $commit, $folder) {
    git init --quiet $folder
    git -C $folder fetch --quiet --depth 1 "https://github.com/$repository" $commit
    git -C $folder checkout --quiet FETCH_HEAD
}

if ($Kept) { $Kept = [IO.Path]::GetFullPath($Kept, $PWD) }
if ($Kept -and (Test-Path $Kept)) {
    $built = $Kept
    Write-Host "Using the library built earlier"
} else {
    $work = Join-Path ([IO.Path]::GetTempPath()) "ratex-$([Guid]::NewGuid())"
    Get-Commit 'Sylinko/RaTeX.Net' $bindings "$work/bindings"
    Get-Commit 'erweixin/RaTeX' $engine "$work/engine"
    Copy-Item "$work/bindings/build/Cargo.lock" "$work/engine/Cargo.lock"

    rustup toolchain install $rust --profile minimal --target x86_64-pc-windows-msvc
    $env:RUSTFLAGS = '-C target-feature=+crt-static'
    Push-Location "$work/engine"
    try {
        cargo "+$rust" build --locked --release -p ratex-ffi --target x86_64-pc-windows-msvc
    } finally {
        Pop-Location
    }

    $built = "$work/engine/target/x86_64-pc-windows-msvc/release/ratex_ffi.dll"
}

$bytes = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($built))
if ($bytes -match '(?i)vcruntime\d+(_\d+)?\.dll|api-ms-win-crt') {
    throw "The library still needs $($Matches[0])."
}
if ($Kept -and $built -ne $Kept) {
    New-Item -ItemType Directory -Force (Split-Path $Kept) | Out-Null
    Copy-Item $built $Kept
}
Copy-Item $built $library -Force
Write-Host "Replaced $library"
