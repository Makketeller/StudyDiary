# Opens Inse with a made-up diary. It never reads or changes your own:
# this one Inse is told that your user folder is a folder of the demo's.
# Everything in the demo's folder is made anew each time, with dates counted from today.
param([string]$Program)
$ErrorActionPreference = 'Stop'
$demo = Join-Path ([IO.Path]::GetTempPath()) 'inse-demo'
$minimum = [version]'1.0.0.0'

function Find-Inse {
    if ($Program) { return $Program }
    $places = @(Join-Path (Split-Path $PSScriptRoot) 'Inse.exe')
    $places += @(Get-Process Inse -ErrorAction SilentlyContinue | ForEach-Object { $_.Path })
    $link = Join-Path ([Environment]::GetFolderPath('Programs')) 'Inse.lnk'
    if (Test-Path -LiteralPath $link) {
        $places += (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath
    }
    $places += Join-Path $env:LOCALAPPDATA 'Programs\Inse\Inse.exe'
    $folders = "$env:USERPROFILE\Downloads", "$env:USERPROFILE\Desktop", [Environment]::GetFolderPath('Desktop')
    $places += @(Get-ChildItem $folders -Filter 'Inse*.exe' -File -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | ForEach-Object { $_.FullName })
    foreach ($place in $places) {
        if ($place -and (Test-Path -LiteralPath $place) -and
            [version](Get-Item -LiteralPath $place).VersionInfo.FileVersion -ge $minimum) { return $place }
    }
}

try {
    $inse = Find-Inse
    if (-not $inse) {
        Write-Host 'I could not find Inse 1.0 or newer. Put Inse.exe in the same folder as "Start the demo (Windows)", and try again.'
        exit 1
    }
    if (Test-Path -LiteralPath $demo) {
        try { Remove-Item -LiteralPath $demo -Recurse -Force }
        catch { Write-Host 'The demo is already open. Close that window first, and try again.'; exit 1 }
    }

    $data = Join-Path $demo 'AppData\Local\studydiary'
    foreach ($folder in 'AppData\Local', 'AppData\Roaming\Microsoft\Windows\Start Menu\Programs', 'Desktop', 'Documents', 'Downloads', 'Pictures') {
        New-Item -ItemType Directory -Force (Join-Path $demo $folder) | Out-Null
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'diary') $data -Recurse

    $payload = Join-Path $data 'profiles\default\payload.json'
    $today = [DateTime]::Today
    $inDays = [Text.RegularExpressions.MatchEvaluator] {
        param($match) $today.AddDays(-[int]$match.Groups[1].Value).ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)
    }
    $text = [IO.File]::ReadAllText($payload)
    [IO.File]::WriteAllText($payload, [regex]::Replace($text, '@D-(\d+)@', $inDays))

    $start = New-Object Diagnostics.ProcessStartInfo $inse
    $start.UseShellExecute = $false
    $start.WorkingDirectory = $demo
    $start.EnvironmentVariables['USERPROFILE'] = $demo
    [Diagnostics.Process]::Start($start) | Out-Null
}
catch {
    Write-Host "The demo could not start: $_"
    exit 1
}
