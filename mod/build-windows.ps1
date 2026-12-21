# Builds the VS Cheatsheet Bridge plugin on Windows and copies it into the game.
#
#   Double-click mod\build-windows.cmd            finds the game in your Steam libraries
#   mod\build-windows.cmd "D:\SteamLibrary\steamapps\common\Vampire Survivors"
#
# If BepInEx is missing in the game folder, or older than 6.0.0-be.794 (older builds crash the
# game since its update 1.17), the script offers to install BepInEx 6.0.0-be.794 (IL2CPP,
# win-x64) from builds.bepinex.dev, checked against the checksum below.
# If the game has not been started with BepInEx yet, it offers to start it once through Steam,
# waits until BepInEx has prepared the game and asks you to close it. Both only after a yes.
#
# The build needs the .NET SDK and Node.js. If they are not installed, the script downloads
# them into %LOCALAPPDATA%\vs-cheatsheet-build: the .NET SDK with Microsoft's install script,
# Node.js from nodejs.org, checked against its published checksum. The build's caches go there
# too. Delete that folder to remove all of it. DOTNET_CHANNEL=... picks another .NET SDK version.
#
# The build output (bin, obj, release ZIP) also goes to %LOCALAPPDATA%\vs-cheatsheet-build\build,
# not into the project. Windows' Controlled Folder Access (Defender's ransomware protection)
# keeps dotnet.exe and node.exe from writing into Documents, Desktop and other protected
# folders, which is where the extracted project often is; %LOCALAPPDATA% is never protected.
#
# Runs in Windows PowerShell 5.1 (part of Windows 10 and 11) and in PowerShell 7.
param([string]$GameDir = $env:VS_GAME_DIR)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue' # downloads are much faster without the progress bar in 5.1

$AppId = 1794680 # Vampire Survivors on Steam
$DotnetChannel = if ($env:DOTNET_CHANNEL) { $env:DOTNET_CHANNEL } else { '10.0' } # current LTS
$NodeMajor = 24  # the same as the app's CI
$BepInExBuild = 794 # oldest BepInEx build that runs the game since 1.17 (Unity 6000.3)
$BepInExName = 'BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794+54792c7.zip'
$BepInExUrl = 'https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794%2B54792c7.zip'
$BepInExSha256 = '0DB23E255F957D8C8E1EB5FA4C3A02487B14B9440EB2864ABF30E9EC76CA1F60'
$VersionUrl = 'https://raw.githubusercontent.com/Brombeerstrauss/vampire-survivors-cheatsheet/main/mod/VSCheatsheetBridge/VSCheatsheetBridge.csproj'
$ZipUrl = 'https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/archive/refs/heads/main.zip'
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

# The build number of the BepInEx in the game folder (788 for 6.0.0-be.788), $null if unknown.
function Get-BepInExBuild([string]$Dir) {
    $dll = Join-Path $Dir 'BepInEx\core\BepInEx.Core.dll'
    try { $text = [System.IO.File]::ReadAllText($dll, [System.Text.Encoding]::GetEncoding(28591)) } catch { return $null }
    if ($text -match '6\.0\.0-be\.(\d+)') { return [int]$Matches[1] }
    return $null
}

# What the game folder still needs: NoExe, Nested (BepInEx extracted into a subfolder),
# NoBepInEx, NoWinhttp, OldBepInEx (older than $BepInExBuild), NotPrepared (game not started
# with BepInEx yet) or Ready.
function Get-GameState([string]$Dir) {
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'VampireSurvivors.exe'))) { return 'NoExe' }
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'BepInEx\core\BepInEx.Unity.IL2CPP.dll'))) {
        $nested = Get-ChildItem -LiteralPath $Dir -Directory -ErrorAction SilentlyContinue |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'BepInEx\core') } | Select-Object -First 1
        if ($nested) { return 'Nested' }
        return 'NoBepInEx'
    }
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'winhttp.dll'))) { return 'NoWinhttp' }
    $build = Get-BepInExBuild $Dir
    if ($null -ne $build -and $build -lt $BepInExBuild) { return 'OldBepInEx' }
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'BepInEx\interop\VampireSurvivors.Runtime.dll'))) { return 'NotPrepared' }
    return 'Ready'
}

function Confirm-Step([string]$Question) {
    Write-Host ''
    $answer = Read-Host "$Question [Y/n]"
    return ($answer -eq '' -or $answer -match '^(y|yes|j|ja)$')
}

# Downloads BepInEx 6.0.0-be.794, checks it and extracts it into the game folder. Files that
# are there already are replaced, except doorstop_config.ini; BepInEx's plugins and config stay.
# The interop files of an older BepInEx are deleted, so the next game start makes them anew.
function Install-BepInEx([string]$Dir) {
    Say 'Downloading BepInEx 6.0.0-be.794 from builds.bepinex.dev (about 40 MB) ...'
    Assert-Space
    $zip = Join-Path $Tools $BepInExName
    Download $BepInExUrl $zip
    if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $BepInExSha256) {
        Remove-Item -LiteralPath $zip -Force
        Fail "The BepInEx download doesn't match its known checksum, so it was not installed." `
            'Run the script again. If it keeps happening, install BepInEx by hand, see mod/README.md.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $root = [System.IO.Path]::GetFullPath($Dir).TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
    $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($entry in $archive.Entries) {
            $target = [System.IO.Path]::GetFullPath((Join-Path $Dir $entry.FullName))
            if (-not $target.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) { continue }
            if ($entry.FullName.EndsWith('/')) { New-Item -ItemType Directory -Force -Path $target | Out-Null; continue }
            if ($entry.Name -eq 'doorstop_config.ini' -and (Test-Path -LiteralPath $target)) { continue }
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
        }
    }
    finally {
        $archive.Dispose()
    }
    Remove-Item -LiteralPath $zip -Force
    $interop = Join-Path $Dir 'BepInEx\interop'
    if (Test-Path -LiteralPath $interop) { Remove-Item -LiteralPath $interop -Recurse -Force }
    Write-Host "    BepInEx is installed in $Dir"
}

# Starts the game through Steam and waits until BepInEx has prepared it (the interop files are
# there and haven't changed for a while, or BepInEx's log says it is done), then waits for you
# to close the game. The script doesn't close the game itself.
function Start-GameOnce([string]$Dir) {
    Say 'Starting Vampire Survivors through Steam, so BepInEx can prepare the game ...'
    Write-Host '    The first start with BepInEx takes a few minutes, with a console window next to the game.'
    Start-Process "steam://rungameid/$AppId"
    $deadline = (Get-Date).AddMinutes(3)
    while (-not (Get-Process -Name 'VampireSurvivors' -ErrorAction SilentlyContinue)) {
        if ((Get-Date) -gt $deadline) {
            Fail "The game didn't start." `
                'Start Vampire Survivors from Steam yourself, wait for its main menu, close it and run this script again.'
        }
        Start-Sleep -Seconds 2
    }
    $interop = Join-Path $Dir 'BepInEx\interop'
    $runtime = Join-Path $interop 'VampireSurvivors.Runtime.dll'
    $log = Join-Path $Dir 'BepInEx\LogOutput.log'
    $deadline = (Get-Date).AddMinutes(20)
    $lastSeen = $null
    $quietSince = Get-Date
    Write-Host -NoNewline '    Waiting for BepInEx '
    while ($true) {
        Start-Sleep -Seconds 5
        Write-Host -NoNewline '.'
        if (Test-Path -LiteralPath $runtime) {
            $latest = (Get-ChildItem -LiteralPath $interop -File -ErrorAction SilentlyContinue | Measure-Object -Property LastWriteTime -Maximum).Maximum
            if ($latest -ne $lastSeen) { $lastSeen = $latest; $quietSince = Get-Date }
            $done = (Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern 'Chainloader startup complete' -SimpleMatch -Quiet)
            if ($done -or ((Get-Date) - $quietSince).TotalSeconds -ge 30) { break }
        }
        if (-not (Get-Process -Name 'VampireSurvivors' -ErrorAction SilentlyContinue)) {
            Write-Host ''
            if (Test-Path -LiteralPath $runtime) { return }
            Fail 'The game was closed before BepInEx had prepared it.' "Run this script again and wait for the game's main menu."
        }
        if ((Get-Date) -gt $deadline) {
            Write-Host ''
            Fail 'BepInEx has not prepared the game within 20 minutes.' `
                "Its log is in $log. Close the game and run this script again."
        }
    }
    Write-Host ''
    Say 'BepInEx has prepared the game. Please close Vampire Survivors now; the build starts once it is closed.'
    while (Get-Process -Name 'VampireSurvivors' -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 2 }
}

# Gets the game folder ready for the build, installing BepInEx and starting the game once
# where needed (after asking).
function Initialize-GameFolder([string]$Dir) {
    $state = Get-GameState $Dir
    if ($state -eq 'NoExe') {
        Fail "VampireSurvivors.exe is not in this folder: $Dir" `
            'Pass the game folder: right-click the game in Steam > Manage > Browse local files.'
    }
    if ($state -eq 'Nested' -or $state -eq 'NoBepInEx' -or $state -eq 'NoWinhttp' -or $state -eq 'OldBepInEx') {
        if ($state -eq 'Nested') { Say 'BepInEx was extracted into a subfolder of the game folder, where the game does not load it.' }
        elseif ($state -eq 'NoBepInEx') { Say 'BepInEx is not installed in the game folder.' }
        elseif ($state -eq 'OldBepInEx') { Say "BepInEx 6.0.0-be.$(Get-BepInExBuild $Dir) in the game folder is too old: since the game's update 1.17 it crashes the game. 6.0.0-be.$BepInExBuild is needed." }
        else { Say 'BepInEx is incomplete in the game folder: winhttp.dll is missing.' }
        if (Get-Process -Name 'VampireSurvivors' -ErrorAction SilentlyContinue) {
            Fail 'Vampire Survivors is running.' 'Close the game and run this script again.'
        }
        if (-not (Confirm-Step 'Download BepInEx 6.0.0-be.794 and install it into the game folder now?')) {
            Fail 'BepInEx is needed.' 'Install BepInEx-Unity.IL2CPP-win-x64 6.0.0-be.794 by hand, see mod/README.md.'
        }
        Install-BepInEx $Dir
        if ($state -eq 'Nested') { Write-Host '    The extra BepInEx folder inside the game folder is no longer needed; you can delete it.' }
        $state = Get-GameState $Dir
    }
    if ($state -eq 'NotPrepared') {
        Say 'BepInEx has not prepared the game yet: the game needs one start with BepInEx.'
        if (Get-Process -Name 'VampireSurvivors' -ErrorAction SilentlyContinue) {
            Fail 'Vampire Survivors is running.' 'Close the game and run this script again.'
        }
        if (-not (Confirm-Step 'Start the game once through Steam now? (It takes a few minutes; you close it when asked.)')) {
            Fail 'The game needs one start with BepInEx.' `
                'Start it from Steam, wait for the main menu (a few minutes), close it and run this script again.'
        }
        Start-GameOnce $Dir
        if ((Get-GameState $Dir) -ne 'Ready') {
            Fail 'BepInEx has still not prepared the game.' "Look at the log: $(Join-Path $Dir 'BepInEx\LogOutput.log')"
        }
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
        Write-Host '    A few hundred MB, then thousands of files to unpack: this usually takes 2 to 10 minutes,'
        Write-Host '    without a progress display. The script goes on by itself once it is done.'
        Write-Host '    Do not click into this window meanwhile: Windows then pauses the script (the title starts'
        Write-Host '    with "Select"); press Esc to let it go on.'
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

# Is there a newer version on GitHub than the one in this folder? Then say so, with the link:
# downloading it is up to you. Offline or without an answer, nothing happens. Enter means no.
function Test-NewerVersion {
    $csproj = [System.IO.File]::ReadAllText((Join-Path $Project 'VSCheatsheetBridge.csproj'))
    $here = [regex]::Match($csproj, '<Version>\s*([0-9][0-9.]*)\s*</Version>').Groups[1].Value
    try { $remote = "$((Invoke-WebRequest -Uri $VersionUrl -UseBasicParsing -TimeoutSec 15).Content)" } catch { return }
    $latest = [regex]::Match($remote, '<Version>\s*([0-9][0-9.]*)\s*</Version>').Groups[1].Value
    $l = $null; $h = $null
    if (-not [version]::TryParse($latest, [ref]$l) -or -not [version]::TryParse($here, [ref]$h) -or $l -le $h) { return }
    Say "A newer version is on GitHub: $latest (this folder has $here)."
    Write-Host "    Download the project again and run its script: $ZipUrl"
    Write-Host ''
    $answer = Read-Host "Install the older version $here anyway? [y/N]"
    if ($answer -match '^(y|yes|j|ja)$') { return }
    Fail "Stopped, so you can install version $latest first." "Download: $ZipUrl"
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
    Test-NewerVersion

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
    Initialize-GameFolder $game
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
    # Output outside the project, see the top of this file. The paths end in "/": a "\" before
    # the closing quote would escape it, and MSBuild needs the trailing separator.
    $out = Join-Path $Tools 'build'
    & dotnet build $Project -c Release -nodeReuse:false -p:UseSharedCompilation=false "-p:GameDir=$game" `
        "-p:BaseOutputPath=$out/bin/" "-p:BaseIntermediateOutputPath=$out/obj/" "-p:ReleaseDir=$out\release"
    if ($LASTEXITCODE -ne 0) { Fail 'The build failed, see the messages above.' }

    $csproj = [System.IO.File]::ReadAllText((Join-Path $Project 'VSCheatsheetBridge.csproj'))
    $version = [regex]::Match($csproj, '<Version>([^<]+)</Version>').Groups[1].Value
    $built = Join-Path $out 'bin\Release\VSCheatsheetBridge.dll'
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
    $zip = Join-Path $out "release\VSCheatsheetBridge-$version.zip"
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
