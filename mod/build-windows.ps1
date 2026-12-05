# Builds the VS Cheatsheet Bridge plugin on Windows and copies it into the game.
#
#   Double-click mod\build-windows.cmd            finds the game in your Steam libraries
#   mod\build-windows.cmd "D:\SteamLibrary\steamapps\common\Vampire Survivors"
#
# Before that, BepInEx has to be installed in the game folder and the game started once with
# it: mod/README.md, "Installing BepInEx".
#
# The build needs the .NET SDK and Node.js. If they are not installed, the script downloads
# them into %LOCALAPPDATA%\vs-cheatsheet-build: the .NET SDK with Microsoft's install script,
# Node.js from nodejs.org, checked against its published checksum. The build's caches go there
# too. Delete that folder to remove all of it. DOTNET_CHANNEL=... picks another .NET SDK version.
#
# Runs in Windows PowerShell 5.1 (part of Windows 10 and 11) and in PowerShell 7.
param([string]$GameDir = $env:VS_GAME_DIR)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue' # downloads are much faster without the progress bar in 5.1

$AppId = 1794680 # Vampire Survivors on Steam
$DotnetChannel = if ($env:DOTNET_CHANNEL) { $env:DOTNET_CHANNEL } else { '10.0' } # current LTS
$NodeMajor = 24  # the same as the app's CI
$Tools = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'vs-cheatsheet-build' } else { Join-Path $HOME '.vs-cheatsheet-build' }
$Repo = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Repo 'mod\VSCheatsheetBridge'

function Say([string]$Text) {
    Write-Host ''
    Write-Host "==> $Text" -ForegroundColor Cyan
}

# First line: what went wrong. Further lines: what to do about it.
function Fail {
    param([string]$First, [Parameter(ValueFromRemainingArguments = $true)][string[]]$More)
    Write-Host ''
    Write-Host "Error: $First" -ForegroundColor Red
    foreach ($line in $More) { Write-Host "       $line" -ForegroundColor Red }
    exit 1
}

function Download([string]$Url, [string]$Target) {
    try {
        Invoke-WebRequest -Uri $Url -OutFile $Target -UseBasicParsing
    }
    catch {
        Fail "Download failed: $Url" "Check the internet connection and run the script again." "($($_.Exception.Message))"
    }
}

function Assert-Space {
    New-Item -ItemType Directory -Force -Path $Tools | Out-Null
    $drive = New-Object System.IO.DriveInfo ([System.IO.Path]::GetPathRoot($Tools))
    $free = [math]::Floor($drive.AvailableFreeSpace / 1MB)
    if ($free -lt 1500) {
        Fail "Not enough free disk space for the build tools: $free MB free, about 1500 MB needed." "They go to $Tools."
    }
}

# Values of one key in Steam's .vdf and .acf files.
function Get-VdfValues([string]$Key, [string]$File) {
    $re = '^\s*"' + [regex]::Escape($Key) + '"\s+"(.*)"\s*$'
    foreach ($line in [System.IO.File]::ReadAllLines($File)) {
        $m = [regex]::Match($line, $re)
        if ($m.Success) { $m.Groups[1].Value.Replace('\\', '\') }
    }
}

# The game folder from Steam's list of libraries, or $null. Only libraries with the game's app
# manifest count: Steam keeps no manifest for removed games, but a folder may be left behind.
function Find-Game {
    $roots = New-Object System.Collections.Generic.List[string]
    foreach ($key in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
        $props = Get-ItemProperty -Path $key -ErrorAction SilentlyContinue
        if (-not $props) { continue }
        foreach ($name in 'SteamPath', 'InstallPath') {
            $value = $props.$name
            if ($value) { $roots.Add(($value -replace '/', '\')) }
        }
    }
    if (${env:ProgramFiles(x86)}) { $roots.Add((Join-Path ${env:ProgramFiles(x86)} 'Steam')) }
    foreach ($root in ($roots | Select-Object -Unique)) {
        $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
        if (-not (Test-Path -LiteralPath $vdf)) { continue }
        foreach ($lib in @($root) + @(Get-VdfValues 'path' $vdf)) {
            $acf = Join-Path $lib "steamapps\appmanifest_$AppId.acf"
            if (-not (Test-Path -LiteralPath $acf)) { continue }
            $name = @(Get-VdfValues 'installdir' $acf) | Select-Object -First 1
            if (-not $name) { continue }
            $dir = Join-Path $lib "steamapps\common\$name"
            if (Test-Path -LiteralPath $dir -PathType Container) { return $dir }
        }
    }
    return $null
}

function Test-GameFolder([string]$Dir) {
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'VampireSurvivors.exe'))) {
        Fail "VampireSurvivors.exe is not in this folder: $Dir" `
            "Pass the game folder: right-click the game in Steam > Manage > Browse local files."
    }
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'BepInEx\core\BepInEx.Unity.IL2CPP.dll'))) {
        # A common mistake: the ZIP was extracted into a folder of its own inside the game folder.
        $nested = Get-ChildItem -LiteralPath $Dir -Directory -ErrorAction SilentlyContinue |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'BepInEx\core') } | Select-Object -First 1
        if ($nested) {
            Fail "BepInEx was extracted into a subfolder: $($nested.FullName)" `
                "Move everything inside it (BepInEx, dotnet, winhttp.dll, doorstop_config.ini ...)" `
                "up into the game folder, start the game once and run this script again."
        }
        Fail "BepInEx is not installed in the game folder." `
            "Extract BepInEx-Unity.IL2CPP-win-x64 6.0.0-be.788 into it (where VampireSurvivors.exe is)," `
            "start the game once and run this script again. See mod/README.md."
    }
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'winhttp.dll'))) {
        Fail "winhttp.dll is missing in the game folder, so BepInEx doesn't start with the game." `
            "Extract the whole BepInEx ZIP into the game folder again."
    }
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'BepInEx\interop\VampireSurvivors.Runtime.dll'))) {
        Fail "BepInEx has not prepared the game yet." `
            "Start the game once and wait for the main menu (the first start takes a few minutes)," `
            "close it and run this script again."
    }
}

# Highest major version of the .NET SDKs this dotnet.exe knows (0 if none).
function Get-SdkMajor([string]$Exe) {
    $ErrorActionPreference = 'Continue'
    $best = 0
    try { $sdks = & $Exe --list-sdks 2>$null } catch { return 0 }
    foreach ($line in @($sdks)) {
        if ("$line" -match '^(\d+)\.') { $best = [math]::Max($best, [int]$Matches[1]) }
    }
    return $best
}

# Puts a .NET SDK on PATH: the installed one (6 or newer), or one downloaded into $Tools\dotnet.
function Use-Dotnet {
    $installed = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($installed -and (Get-SdkMajor $installed.Source) -ge 6) {
        Say "Using the installed .NET SDK $(& $installed.Source --version)"
        return
    }
    $dir = Join-Path $Tools 'dotnet'
    $exe = Join-Path $dir 'dotnet.exe'
    if (-not (Test-Path -LiteralPath $exe) -or (Get-SdkMajor $exe) -lt 6) {
        Say "Downloading the .NET SDK $DotnetChannel with Microsoft's install script ..."
        Assert-Space
        $script = Join-Path $Tools 'dotnet-install.ps1'
        Download 'https://dot.net/v1/dotnet-install.ps1' $script
        $tmp = "$dir.tmp"
        if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
        try { & $script -Channel $DotnetChannel -InstallDir $tmp -NoPath } catch { Write-Host $_ }
        if (-not (Test-Path -LiteralPath (Join-Path $tmp 'dotnet.exe'))) {
            Fail "Installing the .NET SDK failed, see the messages above." "Check the internet connection and run the script again."
        }
        if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
        Remove-Item -LiteralPath $script -Force
        Move-Item -LiteralPath $tmp -Destination $dir
    }
    $env:DOTNET_ROOT = $dir
    $env:DOTNET_MULTILEVEL_LOOKUP = '0'
    $env:PATH = "$dir;$env:PATH"
    Say "Using the .NET SDK $(& $exe --version) from $dir"
}

# Puts Node.js on PATH: the installed one (18 or newer), or one downloaded into $Tools\node.
function Use-Node {
    $installed = Get-Command node -ErrorAction SilentlyContinue
    if ($installed) {
        $version = "$(& $installed.Source --version)"
        if ($version -match '^v(\d+)\.' -and [int]$Matches[1] -ge 18) {
            Say "Using the installed Node.js $version"
            return
        }
    }
    $dir = Join-Path $Tools 'node'
    $exe = Join-Path $dir 'node.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        $arch = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
        Say "Downloading Node.js $NodeMajor from nodejs.org (about 35 MB) ..."
        Assert-Space
        $base = "https://nodejs.org/dist/latest-v$NodeMajor.x"
        $sums = Join-Path $Tools 'node-SHASUMS256.txt'
        Download "$base/SHASUMS256.txt" $sums
        $hash = $null; $file = $null
        foreach ($line in [System.IO.File]::ReadAllLines($sums)) {
            if ($line -match "^([0-9a-f]{64})\s+(node-v[0-9.]+-win-$arch\.zip)$") { $hash = $Matches[1]; $file = $Matches[2]; break }
        }
        if (-not $file) { Fail "nodejs.org lists no Node.js $NodeMajor for Windows $arch." }
        $zip = Join-Path $Tools $file
        Download "$base/$file" $zip
        if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $hash.ToUpperInvariant()) {
            Remove-Item -LiteralPath $zip -Force
            Fail "The Node.js download is damaged: its checksum does not match." "Run the script again."
        }
        $tmp = "$dir.tmp"
        if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [System.IO.Compression.ZipFile]::ExtractToDirectory($zip, $tmp)
        $inner = Get-ChildItem -LiteralPath $tmp -Directory | Select-Object -First 1
        if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
        Move-Item -LiteralPath $inner.FullName -Destination $dir
        Remove-Item -LiteralPath $tmp, $zip, $sums -Recurse -Force
    }
    $env:PATH = "$dir;$env:PATH"
    Say "Using Node.js $(& $exe --version) from $dir"
}

function Main {
    if ($env:OS -ne 'Windows_NT') {
        Fail "This script is for Windows." "On Linux and the Steam Deck use: bash mod/build-linux.sh"
    }
    if (-not (Test-Path -LiteralPath (Join-Path $Project 'VSCheatsheetBridge.csproj'))) {
        Fail "The mod's project is not next to this script." "Run it from the extracted project folder: mod\build-windows.cmd"
    }
    # Downloads from Windows PowerShell 5.1 need TLS 1.2 switched on.
    try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12 } catch { }

    Say 'Looking for Vampire Survivors ...'
    $game = $GameDir
    if (-not $game) {
        $game = Find-Game
        if (-not $game) {
            Fail 'Vampire Survivors was not found in your Steam libraries.' `
                'Pass the game folder: mod\build-windows.cmd "D:\SteamLibrary\steamapps\common\Vampire Survivors"' `
                'Steam shows it via right-click on the game > Manage > Browse local files.'
        }
    }
    $game = $game.Trim().Trim('"').TrimEnd('\', '/')
    if (-not (Test-Path -LiteralPath $game -PathType Container)) { Fail "This folder does not exist: $game" }
    $game = (Resolve-Path -LiteralPath $game).ProviderPath.TrimEnd('\')
    Write-Host "    $game"
    Test-GameFolder $game
    if (Get-Process -Name 'VampireSurvivors' -ErrorAction SilentlyContinue) {
        Fail 'Vampire Survivors is running.' 'Close the game and run this script again: the plugin can''t be replaced while it runs.'
    }

    # Everything the build keeps outside the project goes to $Tools, so deleting that folder
    # removes it all. No telemetry, no ASP.NET development certificate.
    $env:DOTNET_CLI_HOME = Join-Path $Tools 'home'
    $env:NUGET_PACKAGES = Join-Path $Tools 'nuget'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    New-Item -ItemType Directory -Force -Path $env:DOTNET_CLI_HOME | Out-Null
    Use-Dotnet
    Use-Node

    Say 'Building the plugin ...'
    New-Item -ItemType Directory -Force -Path (Join-Path $game 'BepInEx\plugins') | Out-Null
    & dotnet build $Project -c Release -nodeReuse:false -p:UseSharedCompilation=false "-p:GameDir=$game"
    if ($LASTEXITCODE -ne 0) { Fail 'The build failed, see the messages above.' }

    $csproj = [System.IO.File]::ReadAllText((Join-Path $Project 'VSCheatsheetBridge.csproj'))
    $version = [regex]::Match($csproj, '<Version>([^<]+)</Version>').Groups[1].Value
    $built = Join-Path $Project 'bin\Release\VSCheatsheetBridge.dll'
    $pluginDir = Join-Path $game 'BepInEx\plugins\VSCheatsheetBridge'
    $installed = Join-Path $pluginDir 'VSCheatsheetBridge.dll'
    if (-not (Test-Path -LiteralPath $installed) -or
        (Get-FileHash -LiteralPath $built).Hash -ne (Get-FileHash -LiteralPath $installed).Hash) {
        Fail 'The plugin was built, but not copied into the game.' `
            "Copy VSCheatsheetBridge.dll and cheatsheet-data.json from $(Split-Path -Parent $built)" `
            "to $pluginDir yourself."
    }

    Say "Done: VS Cheatsheet Bridge $version is installed in the game."
    Write-Host "    Plugin:      $pluginDir"
    $zip = Join-Path $Repo "mod\release\VSCheatsheetBridge-$version.zip"
    if (Test-Path -LiteralPath $zip) { Write-Host "    Release ZIP: $zip" }
    if (Test-Path -LiteralPath $Tools) {
        $size = (Get-ChildItem -LiteralPath $Tools -Recurse -File -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum
        Write-Host ("    Build tools and caches: {0} ({1:N0} MB). Delete that folder if you no longer need them." -f $Tools, ($size / 1MB))
    }
    Write-Host ''
    Write-Host '    Start the game and begin a run.'
}

# Runs only when started, not when dot-sourced (lets tests call single functions).
if ($MyInvocation.InvocationName -ne '.') { Main }
