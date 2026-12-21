#!/usr/bin/env bash
# Builds the VS Cheatsheet Bridge plugin on Linux, for example on a Steam Deck, and copies it
# into the game. No Windows PC needed.
#
#   bash mod/build-linux.sh                          finds the game in your Steam libraries
#   bash mod/build-linux.sh "/path/to/Vampire Survivors"
#
# If BepInEx is missing in the game folder, or older than 6.0.0-be.794 (older builds crash the
# game since its update 1.17), the script offers to install BepInEx 6.0.0-be.794 (IL2CPP,
# win-x64) from builds.bepinex.dev, checked against the checksum below.
# Proton only loads it with winhttp=native,builtin: if neither the launch option in Steam nor
# the game's Proton prefix has that, the script offers to add it to the prefix (as winecfg or
# protontricks would; the old file is kept). If the game has not been started with BepInEx yet,
# it offers to start it once through Steam, waits until BepInEx has prepared it and asks you
# to close it. Each step only after a yes.
#
# The build needs the .NET SDK and Node.js. If they are not installed, the script downloads
# them into ~/.cache/vs-cheatsheet-build: the .NET SDK with Microsoft's install script, Node.js
# from nodejs.org, checked against its published checksum. The build's caches go there too.
# Delete that folder to remove all of it. DOTNET_CHANNEL=... picks another .NET SDK version.
if [ -z "${BASH_VERSION:-}" ]; then
  echo "Please start the script with bash: bash mod/build-linux.sh" >&2
  exit 1
fi
set -euo pipefail

APP_ID=1794680                          # Vampire Survivors on Steam
DOTNET_CHANNEL=${DOTNET_CHANNEL:-10.0}  # .NET SDK to download (current LTS)
NODE_MAJOR=24                           # Node.js line to download (the same as the app's CI)
BEPINEX_BUILD=794                       # oldest BepInEx build that runs the game since 1.17 (Unity 6000.3)
BEPINEX_NAME=BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794+54792c7.zip
BEPINEX_URL=https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794%2B54792c7.zip
BEPINEX_SHA256=0db23e255f957d8c8e1eb5fa4c3a02487b14b9440eb2864abf30e9ec76ca1f60
LAUNCH_OPTION='WINEDLLOVERRIDES="winhttp=n,b" %command%'
VERSION_URL=https://raw.githubusercontent.com/Brombeerstrauss/vampire-survivors-cheatsheet/main/mod/VSCheatsheetBridge/VSCheatsheetBridge.csproj
ZIP_URL=https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/archive/refs/heads/main.zip
TOOLS=${XDG_CACHE_HOME:-$HOME/.cache}/vs-cheatsheet-build
REPO=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
PROJECT=$REPO/mod/VSCheatsheetBridge

say() { printf '\n==> %s\n' "$*"; }

# First line: what went wrong. Further lines: what to do about it.
fail() {
  printf '\nError: %s\n' "$1" >&2
  shift
  if [ $# -gt 0 ]; then printf '       %s\n' "$@" >&2; fi
  exit 1
}

download() { # url target
  curl --fail --location --proto '=https' --proto-redir '=https' --tlsv1.2 --retry 3 --progress-bar \
    --output "$2" "$1" \
    || fail "Download failed: $1" "Check the internet connection and run the script again."
}

check_space() {
  local free
  mkdir -p "$TOOLS"
  free=$(df -Pm "$TOOLS" | awk 'NR == 2 { print $4 }')
  if ! [ "${free:-0}" -ge 1500 ] 2>/dev/null; then
    fail "Not enough free disk space for the build tools: ${free:-?} MB free, about 1500 MB needed." \
         "They go to $TOOLS."
  fi
}

# Values of one key in Steam's .vdf and .acf files, one per line.
vdf_get() { # key file
  local re="^[[:space:]]*\"$1\"[[:space:]]+\"(.*)\"[[:space:]]*\$" line
  while IFS= read -r line || [ -n "$line" ]; do
    line=${line%$'\r'}
    if [[ $line =~ $re ]]; then printf '%s\n' "${BASH_REMATCH[1]}"; fi
  done < "$2"
}

# The game folder from Steam's list of libraries (internal storage and SD card), or nothing.
# Only libraries with the game's app manifest count: Steam keeps no manifest for removed games,
# but a folder with BepInEx in it may be left behind. The Steam folder itself is checked too,
# because Flatpak's Steam lists its libraries with paths from inside its sandbox.
find_game() {
  local root lib name
  for root in "$HOME/.local/share/Steam" "$HOME/.steam/steam" \
              "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"; do
    [ -f "$root/steamapps/libraryfolders.vdf" ] || continue
    while IFS= read -r lib; do
      [ -f "$lib/steamapps/appmanifest_$APP_ID.acf" ] || continue
      name=$(vdf_get installdir "$lib/steamapps/appmanifest_$APP_ID.acf")
      name=${name%%$'\n'*}
      if [ -n "$name" ] && [ -d "$lib/steamapps/common/$name" ]; then
        printf '%s\n' "$lib/steamapps/common/$name"
        return 0
      fi
    done < <(printf '%s\n' "$root"; vdf_get path "$root/steamapps/libraryfolders.vdf")
  done
  return 0
}

game_running() { pgrep -f 'VampireSurvivors\.exe' >/dev/null 2>&1; }

# A yes/no question where Enter means no. Without a terminal: no.
confirm_no() { # question
  local answer
  [ -t 0 ] || return 1
  printf '\n%s [y/N] ' "$1"
  read -r answer || return 1
  case ${answer,,} in
    y | yes | j | ja) return 0 ;;
    *) return 1 ;;
  esac
}

# Is there a newer version on GitHub than the one in this folder? Then say so, with the link:
# downloading it is up to you. Offline or without an answer, nothing happens.
check_newer_version() {
  local here latest
  here=$(project_version)
  latest=$(curl --fail --silent --location --proto '=https' --max-time 15 "$VERSION_URL" 2>/dev/null \
    | sed -n 's:.*<Version>[[:space:]]*\([0-9][0-9.]*\)[[:space:]]*</Version>.*:\1:p' | head -n 1) || true
  [ -n "$here" ] && [ -n "$latest" ] && [ "$latest" != "$here" ] || return 0
  [ "$(printf '%s\n%s\n' "$here" "$latest" | sort -V | tail -n 1)" = "$latest" ] || return 0
  say "A newer version is on GitHub: $latest (this folder has $here)."
  printf '    Download the project again and run its script: %s\n' "$ZIP_URL"
  confirm_no "Install the older version $here anyway?" \
    || fail "Stopped, so you can install version $latest first." "Download: $ZIP_URL"
}

# What the game folder still needs: NoExe, Nested (BepInEx extracted into a subfolder),
# NoBepInEx, NoWinhttp, OldBepInEx (older than BEPINEX_BUILD), NotPrepared (game not started
# with BepInEx yet) or Ready.
game_state() { # folder
  local dir=$1 sub build
  if ! [ -f "$dir/VampireSurvivors.exe" ]; then echo NoExe; return; fi
  if ! [ -f "$dir/BepInEx/core/BepInEx.Unity.IL2CPP.dll" ]; then
    for sub in "$dir"/*/; do
      if [ -d "${sub}BepInEx/core" ]; then echo Nested; return; fi
    done
    echo NoBepInEx
    return
  fi
  if ! [ -f "$dir/winhttp.dll" ]; then echo NoWinhttp; return; fi
  build=$(bepinex_build "$dir")
  if [ -n "$build" ] && [ "$build" -lt "$BEPINEX_BUILD" ]; then echo OldBepInEx; return; fi
  if ! [ -f "$dir/BepInEx/interop/VampireSurvivors.Runtime.dll" ]; then echo NotPrepared; return; fi
  echo Ready
}

# The build number of the BepInEx in the game folder (788 for 6.0.0-be.788), empty if unknown.
bepinex_build() { # folder
  local found
  found=$(grep -a -o -m 1 '6\.0\.0-be\.[0-9]*' "$1/BepInEx/core/BepInEx.Core.dll" 2>/dev/null | head -n 1 || true)
  printf '%s\n' "${found##*.}"
}

# Asks a yes/no question in the terminal; Enter means yes. Without a terminal: no.
confirm() { # question
  local answer
  [ -t 0 ] || return 1
  printf '\n%s [Y/n] ' "$1"
  read -r answer || return 1
  case ${answer,,} in
    '' | y | yes | j | ja) return 0 ;;
    *) return 1 ;;
  esac
}

extract_zip() { # zip folder
  mkdir -p "$2"
  if command -v unzip >/dev/null 2>&1; then
    unzip -q -o "$1" -d "$2"
  elif command -v bsdtar >/dev/null 2>&1; then
    bsdtar -xf "$1" -C "$2"
  elif command -v python3 >/dev/null 2>&1; then
    python3 -I -m zipfile -e "$1" "$2"
  else
    fail "No tool to unpack ZIP files was found (unzip, bsdtar or python3)." \
         "Extract BepInEx into the game folder by hand, see mod/README.md."
  fi
}

# Downloads BepInEx 6.0.0-be.794, checks it and copies it into the game folder. Files that are
# there already are replaced, except doorstop_config.ini; BepInEx's plugins and config stay.
# The interop files of an older BepInEx are deleted, so the next game start makes them anew.
install_bepinex() { # folder
  local dir=$1 zip=$TOOLS/$BEPINEX_NAME tmp=$TOOLS/bepinex.tmp
  say "Downloading BepInEx 6.0.0-be.794 from builds.bepinex.dev (about 40 MB) ..."
  check_space
  download "$BEPINEX_URL" "$zip"
  if ! printf '%s  %s\n' "$BEPINEX_SHA256" "$zip" | sha256sum --check --status; then
    rm -f "$zip"
    fail "The BepInEx download doesn't match its known checksum, so it was not installed." \
         "Run the script again. If it keeps happening, install BepInEx by hand, see mod/README.md."
  fi
  rm -rf "${tmp:?}"
  extract_zip "$zip" "$tmp"
  if [ -f "$dir/doorstop_config.ini" ]; then rm -f "$tmp/doorstop_config.ini"; fi
  cp -Rf "$tmp/." "$dir/"
  rm -rf "${dir:?}/BepInEx/interop"
  rm -rf "${tmp:?}" "$zip"
  printf '    BepInEx is installed in %s\n' "$dir"
}

# The game's Proton prefix, in the same Steam library as the game.
game_prefix() { # game folder
  printf '%s\n' "${1%/steamapps/common/*}/steamapps/compatdata/$APP_ID/pfx"
}

# Is the launch option for BepInEx set for the game in Steam? (Read only.)
launch_option_set() {
  local f
  for f in "$HOME"/.local/share/Steam/userdata/*/config/localconfig.vdf \
           "$HOME"/.steam/steam/userdata/*/config/localconfig.vdf \
           "$HOME"/.var/app/com.valvesoftware.Steam/.local/share/Steam/userdata/*/config/localconfig.vdf; do
    [ -f "$f" ] || continue
    if awk -v app="\"$APP_ID\"" '
        $1 == app { inside = 1; depth = 0; next }
        inside && /\{/ { depth++ }
        inside && /\}/ { depth--; if (depth <= 0) inside = 0 }
        inside && /"LaunchOptions"/ && /winhttp/ { found = 1 }
        END { exit !found }' "$f"; then
      return 0
    fi
  done
  return 1
}

# Does the prefix's registry load winhttp.dll from the game folder (native first)?
override_set() { # user.reg
  awk '
    /^\[Software\\\\Wine\\\\DllOverrides\]/ { inside = 1; next }
    /^\[/ { inside = 0 }
    inside && /^"winhttp"="native/ { found = 1 }
    END { exit !found }' "$1"
}

# Sets winhttp=native,builtin in the prefix's registry, as winecfg or protontricks would. The
# old file is kept as user.reg.vs-cheatsheet.bak. Only while the game is closed: Wine writes
# the file when the game ends.
add_override() { # user.reg
  local reg=$1
  cp -p "$reg" "$reg.vs-cheatsheet.bak"
  awk -v now="$(date +%s)" '
    function add() { print "\"winhttp\"=\"native,builtin\""; done = 1 }
    /^\[Software\\\\Wine\\\\DllOverrides\]/ { print; inside = 1; next }
    inside && /^"winhttp"=/ { if (!done) add(); next }
    inside && (/^\[/ || /^$/) { if (!done) add(); inside = 0 }
    { print }
    END {
      if (inside && !done) add()
      if (!done) { print ""; print "[Software\\\\Wine\\\\DllOverrides] " now; add() }
    }' "$reg" > "$reg.vs-cheatsheet.tmp"
  mv "$reg.vs-cheatsheet.tmp" "$reg"
}

# Proton only loads BepInEx with winhttp=native,builtin: the launch option in Steam, or the same
# setting in the game's Proton prefix.
ensure_override() { # game folder
  local reg
  if launch_option_set; then
    printf '    The launch option for BepInEx is set in Steam.\n'
    return 0
  fi
  reg=$(game_prefix "$1")/user.reg
  if [ -f "$reg" ] && override_set "$reg"; then
    printf "    The game's Proton prefix loads BepInEx already (winhttp).\n"
    return 0
  fi
  if [ -f "$reg" ]; then
    say "Proton doesn't load BepInEx yet: the game needs winhttp=native,builtin."
    printf '    This can go into the game'"'"'s Proton prefix (like winecfg does), instead of the launch option.\n'
    if confirm "Add it to the game's Proton prefix now? (A copy of the old file is kept.)"; then
      add_override "$reg"
      printf '    Added to %s (old file: user.reg.vs-cheatsheet.bak)\n' "$reg"
      return 0
    fi
  fi
  fail "Proton has to load BepInEx." \
       "In Steam: right-click the game > Properties > General > Launch Options, and enter" \
       "$LAUNCH_OPTION" \
       "Then run this script again."
}

# Starts the game through Steam and waits until BepInEx has prepared it (the interop files are
# there and haven't changed for a while, or BepInEx's log says it is done), then waits for you
# to close the game. The script doesn't close the game itself.
start_game_once() { # folder
  local dir=$1 interop=$1/BepInEx/interop log=$1/BepInEx/LogOutput.log waited=0 quiet=0 last="" newest hinted=0
  say "Starting Vampire Survivors through Steam, so BepInEx can prepare the game ..."
  printf '    The first start with BepInEx takes a few minutes, with a console window next to the game.\n'
  if command -v xdg-open >/dev/null 2>&1; then
    xdg-open "steam://rungameid/$APP_ID" >/dev/null 2>&1 &
  elif command -v steam >/dev/null 2>&1; then
    nohup steam "steam://rungameid/$APP_ID" >/dev/null 2>&1 &
  else
    fail "Steam could not be asked to start the game." \
         "Start Vampire Survivors from Steam yourself, wait for its main menu, close it and run this script again."
  fi
  until game_running; do
    sleep 2
    waited=$((waited + 2))
    [ "$waited" -lt 180 ] || fail "The game didn't start." \
      "Start Vampire Survivors from Steam yourself, wait for its main menu, close it and run this script again."
  done
  printf '    Waiting for BepInEx '
  waited=0
  while true; do
    sleep 5
    waited=$((waited + 5))
    printf '.'
    if [ -f "$interop/VampireSurvivors.Runtime.dll" ]; then
      newest=$(find "$interop" -type f -printf '%T@\n' 2>/dev/null | sort -n | tail -n 1)
      if [ "$newest" != "$last" ]; then last=$newest; quiet=0; else quiet=$((quiet + 5)); fi
      if grep -q 'Chainloader startup complete' "$log" 2>/dev/null || [ "$quiet" -ge 30 ]; then break; fi
    elif [ "$waited" -ge 90 ] && [ "$hinted" = 0 ] && ! [ -f "$log" ]; then
      hinted=1
      printf '\n    BepInEx has not written its log yet. If no console window opened next to the game,\n'
      printf '    Proton does not load BepInEx: close the game, set the launch option\n'
      printf '    %s\n    and run this script again. Still waiting ' "$LAUNCH_OPTION"
    fi
    if ! game_running; then
      printf '\n'
      if [ -f "$interop/VampireSurvivors.Runtime.dll" ]; then return 0; fi
      fail "The game was closed before BepInEx had prepared it." \
           "Run this script again and wait for the game's main menu."
    fi
    if [ "$waited" -ge 1200 ]; then
      printf '\n'
      fail "BepInEx has not prepared the game within 20 minutes." \
           "Its log is in $log. Close the game and run this script again."
    fi
  done
  printf '\n'
  say "BepInEx has prepared the game. Please close Vampire Survivors now; the build starts once it is closed."
  while game_running; do sleep 2; done
}

# Gets the game folder ready for the build: installs BepInEx, lets Proton load it and starts
# the game once where needed, each after asking.
prepare_game() { # folder
  local dir=$1 state
  state=$(game_state "$dir")
  case $state in
    NoExe)
      fail "VampireSurvivors.exe is missing in the game folder." \
        "The mod needs the Windows version of the game, which Steam runs through Proton." \
        "In Steam: right-click the game > Properties > Compatibility > \"Force the use of a" \
        "specific Steam Play compatibility tool\", pick Proton, let Steam download the game," \
        "then run this script again." ;;
    Nested | NoBepInEx | NoWinhttp | OldBepInEx)
      case $state in
        Nested) say "BepInEx was extracted into a subfolder of the game folder, where the game does not load it." ;;
        NoBepInEx) say "BepInEx is not installed in the game folder." ;;
        OldBepInEx) say "BepInEx 6.0.0-be.$(bepinex_build "$dir") in the game folder is too old: since the game's update 1.17 it crashes the game. 6.0.0-be.$BEPINEX_BUILD is needed." ;;
        *) say "BepInEx is incomplete in the game folder: winhttp.dll is missing." ;;
      esac
      ! game_running || fail "Vampire Survivors is running." "Close the game and run this script again."
      confirm "Download BepInEx 6.0.0-be.794 and install it into the game folder now?" \
        || fail "BepInEx is needed." \
                "Extract BepInEx-Unity.IL2CPP-win-x64 6.0.0-be.794 into the game folder by hand, see mod/README.md."
      install_bepinex "$dir"
      if [ "$state" = Nested ]; then
        printf '    The extra BepInEx folder inside the game folder is no longer needed; you can delete it.\n'
      fi
      state=$(game_state "$dir") ;;
  esac
  [ "$state" = NotPrepared ] || return 0
  say "BepInEx has not prepared the game yet: the game needs one start with BepInEx."
  ! game_running || fail "Vampire Survivors is running." "Close the game and run this script again."
  ensure_override "$dir"
  confirm "Start the game once through Steam now? (It takes a few minutes; you close it when asked.)" \
    || fail "The game needs one start with BepInEx." \
            "Start it from Steam, wait for the main menu (a few minutes), close it and run this script again."
  start_game_once "$dir"
  [ "$(game_state "$dir")" = Ready ] || fail "BepInEx has still not prepared the game." \
    "Look at its log: $dir/BepInEx/LogOutput.log"
}

# Puts a .NET SDK on PATH: the installed one, or one downloaded into $TOOLS/dotnet.
use_dotnet() {
  local version dir=$TOOLS/dotnet
  version=$(dotnet --version 2>/dev/null || true)
  if [ "${version%%.*}" -ge 6 ] 2>/dev/null; then
    say "Using the installed .NET SDK $version"
    return
  fi
  if ! [ -x "$dir/dotnet" ] || [ -z "$("$dir/dotnet" --list-sdks 2>/dev/null)" ]; then
    say "Downloading the .NET SDK $DOTNET_CHANNEL with Microsoft's install script ..."
    printf '    A few hundred MB, then thousands of files to unpack: this usually takes 2 to 10 minutes,\n'
    printf '    without a progress display. The script goes on by itself once it is done.\n'
    check_space
    download https://dot.net/v1/dotnet-install.sh "$TOOLS/dotnet-install.sh"
    rm -rf "${dir:?}.tmp"
    bash "$TOOLS/dotnet-install.sh" --channel "$DOTNET_CHANNEL" --install-dir "$dir.tmp" --no-path \
      || fail "Installing the .NET SDK failed, see the messages above." \
              "Check the internet connection and run the script again."
    rm -rf "${dir:?}"
    rm -f "$TOOLS/dotnet-install.sh"
    mv "$dir.tmp" "$dir"
  fi
  export DOTNET_ROOT=$dir PATH=$dir:$PATH
  say "Using the .NET SDK $(dotnet --version) from $dir"
}

# Puts Node.js on PATH: the installed one (18 or newer), or one downloaded into $TOOLS/node.
use_node() {
  local major dir=$TOOLS/node
  major=$(node -p 'process.versions.node.split(".")[0]' 2>/dev/null || true)
  if [ "$major" -ge 18 ] 2>/dev/null; then
    say "Using the installed Node.js $(node --version)"
    return
  fi
  if ! [ -x "$dir/bin/node" ]; then
    [ "$(uname -m)" = x86_64 ] || fail "Node.js is only downloaded for x86_64 here." \
      "Install Node.js 18 or newer yourself and run the script again."
    say "Downloading Node.js $NODE_MAJOR from nodejs.org (about 55 MB) ..."
    check_space
    local base=https://nodejs.org/dist/latest-v$NODE_MAJOR.x sums=$TOOLS/node-SHASUMS256.txt line file
    download "$base/SHASUMS256.txt" "$sums"
    line=$(grep -m 1 -E '  node-v[0-9.]+-linux-x64\.tar\.gz$' "$sums") \
      || fail "nodejs.org lists no Node.js $NODE_MAJOR for Linux x64."
    file=${line##* }
    download "$base/$file" "$TOOLS/$file"
    if ! (cd "$TOOLS" && printf '%s\n' "$line" | sha256sum --check --status); then
      rm -f "$TOOLS/$file"
      fail "The Node.js download is damaged: its checksum does not match." "Run the script again."
    fi
    rm -rf "${dir:?}.tmp"
    mkdir -p "$dir.tmp"
    tar -xzf "$TOOLS/$file" -C "$dir.tmp" --strip-components=1
    rm -rf "${dir:?}"
    rm -f "$TOOLS/$file" "$sums"
    mv "$dir.tmp" "$dir"
  fi
  export PATH=$dir/bin:$PATH
  say "Using Node.js $(node --version) from $dir"
}

project_version() {
  local line re='<Version>([^<]+)</Version>'
  while IFS= read -r line; do
    if [[ $line =~ $re ]]; then printf '%s\n' "${BASH_REMATCH[1]}"; return 0; fi
  done < "$PROJECT/VSCheatsheetBridge.csproj"
  return 0
}

main() {
  [ "$(uname -s)" = Linux ] || fail "This script is for Linux, for example the Steam Deck." \
    "On Windows, build as described in mod/README.md."
  [ -f "$PROJECT/VSCheatsheetBridge.csproj" ] || fail "The mod's project is not next to this script." \
    "Run it from the extracted project folder: bash mod/build-linux.sh"
  check_newer_version

  local game=${1:-${VS_GAME_DIR:-}}
  say "Looking for Vampire Survivors ..."
  if [ -z "$game" ]; then
    game=$(find_game)
    [ -n "$game" ] || fail "Vampire Survivors was not found in your Steam libraries." \
      "Pass the game folder: bash mod/build-linux.sh \"/path/to/Vampire Survivors\"" \
      "Steam shows it via right-click on the game > Manage > Browse local files."
  fi
  [ -d "$game" ] || fail "This folder does not exist: $game"
  game=$(cd "$game" && pwd)
  printf '    %s\n' "$game"
  prepare_game "$game"

  # Everything the build writes outside the project goes to $TOOLS: .NET and NuGet keep their
  # settings and caches in the home folder, so the build gets its own. The build needs no
  # language data, so .NET does not need ICU. No telemetry, no ASP.NET development certificate.
  export HOME=$TOOLS/home DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
         DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
  unset XDG_CONFIG_HOME XDG_DATA_HOME XDG_CACHE_HOME
  mkdir -p "$HOME"
  use_dotnet
  use_node

  say "Building the plugin ..."
  mkdir -p "$game/BepInEx/plugins"
  dotnet build "$PROJECT" -c Release -nodeReuse:false -p:UseSharedCompilation=false "-p:GameDir=$game" \
    || fail "The build failed, see the messages above."

  local version built installed zip
  version=$(project_version)
  built=$PROJECT/bin/Release/VSCheatsheetBridge.dll
  installed=$game/BepInEx/plugins/VSCheatsheetBridge/VSCheatsheetBridge.dll
  zip=$REPO/mod/release/VSCheatsheetBridge-$version.zip
  if ! [ -f "$installed" ] || [ "$(sha256sum < "$built")" != "$(sha256sum < "$installed")" ]; then
    fail "The plugin was built, but not copied into the game." \
      "Copy VSCheatsheetBridge.dll and cheatsheet-data.json from $PROJECT/bin/Release" \
      "to $game/BepInEx/plugins/VSCheatsheetBridge/ yourself."
  fi

  say "Done: VS Cheatsheet Bridge $version is installed in the game."
  printf '    Plugin:      %s\n' "${installed%/*}"
  if [ -f "$zip" ]; then printf '    Release ZIP: %s\n' "$zip"; fi
  printf '    Build tools and caches: %s (%s).\n' "$TOOLS" "$(du -sh "$TOOLS" | cut -f 1)"
  printf '    Delete that folder if you no longer need them.\n'
  if pgrep -f 'VampireSurvivors\.exe' >/dev/null 2>&1; then
    printf '\n    The game is running: restart it to load the new plugin.\n'
  else
    printf '\n    Start the game and begin a run.\n'
  fi
}

# Runs only when started, not when sourced (lets tests call single functions).
if [ "${BASH_SOURCE[0]}" = "$0" ]; then
  main "$@"
fi
