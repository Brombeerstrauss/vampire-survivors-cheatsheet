# Vampire Survivors mod: evolution overlay, level-up grades and minimap

**VS Cheatsheet Bridge** is a free, open-source BepInEx 6 (IL2CPP) mod for Vampire Survivors on
Steam, for Windows and Linux, including the Steam Deck (through Proton). Overview page:
https://brombeerstrauss.github.io/vampire-survivors-cheatsheet/mod/ (German:
[mod/de/](https://brombeerstrauss.github.io/vampire-survivors-cheatsheet/mod/de/)).

## Installation

You need Vampire Survivors 1.17 from Steam (on Linux and the Steam Deck its Windows version
through Proton; the script tells you if Steam uses another one) and an internet connection. A
script sets everything up: BepInEx (the mod loader), the build tools, and the plugin itself. It
asks before each step that changes something, and Enter means yes.

### Windows

1. Download the project from GitHub: [Code → Download ZIP](https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/archive/refs/heads/main.zip),
   and extract it anywhere, for example into `Downloads`. Not into the game folder: the script
   finds the game itself.
2. Close the game. In the extracted folder, double-click `mod\build-windows.cmd`. If Windows
   warns about a file from the internet, choose "More info" → "Run anyway" (or "Run").
3. Answer the questions with Enter. The first time, downloading the build tools takes a few
   minutes without a progress display; don't click into the window meanwhile, or Windows pauses
   the script (Esc lets it go on). If BepInEx is new, the script starts the game once and asks
   you to close it when BepInEx is ready (a few minutes).
4. Start the game and begin a run: the overlay and the minimap appear.

### Linux (also Steam Deck)

For Linux PCs with Steam (x86_64) and the Steam Deck, whose SteamOS 3 is a Linux based on Arch
Linux. On the Steam Deck, do steps 1 and 2 in Desktop Mode.

1. Download the project: [Code → Download ZIP](https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/archive/refs/heads/main.zip),
   and extract it anywhere, for example into `Downloads`. Not into the game folder: the script
   finds the game itself.
2. Close the game. Open a terminal (on the Steam Deck: Konsole) and run:

   ```bash
   cd ~/Downloads/vampire-survivors-cheatsheet-main
   bash mod/build-linux.sh
   ```

3. Answer the questions with Enter. The first time, downloading the build tools takes a few
   minutes without a progress display. If BepInEx is new, the script starts the game once and
   asks you to close it when BepInEx is ready (a few minutes).
4. Start the game and begin a run (on the Steam Deck in Game Mode). On the Steam Deck, bind the
   keys F7, F8 and F9 to back buttons in Steam Input (e.g. L4, R4, L5).

**Which ZIP goes where:** the project ZIP from GitHub can be extracted anywhere; the script only
copies the finished plugin into the game (`BepInEx/plugins/VSCheatsheetBridge/`). Afterwards you
can delete the extracted folder, or keep it for updates. Only the BepInEx ZIP (if you install
BepInEx by hand) and a release ZIP (once there is one) are extracted into the game folder, where
`VampireSurvivors.exe` is.

**Update:** download the ZIP again and run the script again, with the game closed. How you learn
about a new version, without anything being downloaded by itself:
- The install scripts warn when the extracted folder is older than the version on GitHub, and
  stop unless you answer "y".
- The cheatsheet app, when connected to the game, says "Mod update: version … is out" if your mod
  is older than the one the app was built with. It needs no request of its own for that.
- In the game, only if you switch on `CheckForUpdates`: once per game start the mod asks GitHub for
  the latest version number and shows "New version … on GitHub" below the overlay's title bar. Off
  by default, because that request shows GitHub your IP address and when you play.

The app's notice works with every version of the mod, because the mod has always reported its
version to the app. The scripts' warning and the in-game check came with version 0.11.0: if your
mod is older, update once by hand as described above.
**Remove the plugin:** delete the folder `BepInEx/plugins/VSCheatsheetBridge/` in the game
folder. **Remove BepInEx too:** also delete `BepInEx/`, `dotnet/`, `winhttp.dll`,
`doorstop_config.ini`, `.doorstop_version` and `changelog.txt`.

**Game update 1.17 (December 15, 2026): BepInEx 6.0.0-be.794 or newer is needed.** With the
older be.788 the game crashes right at its start since that update (on Windows for example
"Exception Processing Message 0xc0000005 - Unexpected parameters"), even without any plugin;
see [BepInEx issue #1440](https://github.com/BepInEx/BepInEx/issues/1440). Fix: close the game,
download the project ZIP again and run the script again: it sees the old BepInEx, offers to
replace it and starts the game once. By hand: extract
`BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794+54792c7.zip` from
[builds.bepinex.dev](https://builds.bepinex.dev/projects/bepinex_be) over the game folder,
delete `BepInEx/interop` and start the game once. To play without mods meanwhile, rename
`winhttp.dll` in the game folder (e.g. to `winhttp.dll.off`). With be.794 the game 1.17 and this
mod (0.15.1) run, tested on the Steam Deck.

What the scripts do in detail, and how to do it by hand, is under "Building" and "Linux and
Steam Deck with Proton" below. Settings: see "Settings".

## What it does

During a run the mod reads the character, weapons and passive items of every player and

- shows an **in-game** overlay with the game's own images. Per weapon: the ingredients of the
  next evolution (faded = missing) and the result. The weapon name is red (ingredients
  missing), yellow (everything there, but a level is still missing; below it "Needed to evolve"
  with current/required level), green (ready, next chest) or white (evolved or no
  evolution). If the evolved weapon can evolve again (e.g. a union with it), a faded "then:"
  line shows that step too, up to two steps ahead. Evolutions with content from DLCs that are
  not installed are left out, also in the grades (without Ode to Castlevania, Thousand Edge has
  no Million Cut). At the very bottom a "missing:" line lists all missing ingredients.
- Language: by default the overlay follows the game's language (German or English). Weapon and
  item names then come from the game itself, exactly as it shows them. If the game's texts
  can't be read, the names come from the app's data: in German the official name or the app's
  own translation.
- Width: the panel grows by itself for long names; names that are still too long wrap.
- Controls: a **click on the title bar** (`[-] Evolutions`) collapses the overlay to that bar
  and expands it again; collapsed, it shows how many evolutions are ready. **Dragging** with the
  left mouse button anywhere on the panel moves it (the position is saved). **F8** switches in
  turn between overlay and minimap, nothing, only the overlay, only the minimap; **F9** resets
  both to the default position; **F7** opens the minimap's menu (see below).
- Co-op: only your own character's evolutions and level-up grades, not your teammates' (online the
  character your camera follows, on one screen player 1). `ShowTeammates = true` adds a block for
  each of them. Other players' passive items count toward your own
  evolutions and are then tagged with their origin ("P2"). Can be turned off with `ShareCoopPassives`.
- **Next up:** while the level-up screen is closed, up to three things to go for, best first, each
  with the main reason: "Dark Rift · for Legacy of Death: Soul River", "Whip to max · recommended".
  Evolutions that are ready for the next chest come first, then the choices that would get the best
  level-up grade (at least a C) if the game offered them now, so list and grades never contradict
  each other. It works for every character, also without recommendations. Only what a level-up can
  bring: nothing without a free slot, from a DLC you don't have, or the wiki advises against. Can be
  turned off with `NextSteps`.
- **Every evolution step in words:** below each weapon, the next evolution and up to two after
  it, with what is still open: "1. Bloody Tear = Whip to max (3/8) + get Hollow Heart", "2.
  Fuwalafuwaloo = Bloody Tear + get Vento Sacro and max it". If a step needs another evolved
  weapon, it says from what; relics, levels and Glimmer techs it needs are named too.
- **How to get what's missing:** weapons and items that your evolutions or the character's
  recommendations need, but that this run's level-ups can't offer because they aren't unlocked yet,
  are listed at the bottom with the way to get them ("Dark Rift, Icebrand: Buy it from the Master
  Librarian ..."), at most three lines. The mod reads what is unlocked from
  the game's own save backup (`AppData/LocalLow/poncle/Vampire Survivors/SaveBackups`); it only
  reads that file, and nothing of it leaves your computer. Such
  weapons get no slot kept free and are not suggested under "Next up"; what level-ups do offer is
  marked "from level-ups" there. Rings and Metaglios, which never come
  up in level-ups, are explained as well. If the save can't be read, the list says "If still
  locked:" instead. The conditions come from the wiki (`src/data/unlocks.json`). Can be turned off
  with `UnlockHints`.
- **Level-up grades:** while the level-up screen is open, the overlay lists its choices, best
  first, each with a grade from A+ to D and the main reasons. The ranking follows what decides a
  level-up in the game: evolutions are the biggest power spike, slots are scarce (6 weapons, 6
  items), and an item helps every weapon whose stats it raises.
  1. **Evolution first.** A choice that brings an evolution closer always ranks above choices
     that don't and gets at least an A: a missing ingredient ("for Bloody Tear"), a level a
     weapon needs while all ingredients are there ("max for ..."), or a new weapon whose
     evolution items you already have ("pairs with Bracer"). **A+** if it also fits your
     current build, is recommended for the character or fits its bonus.
  2. **Within each group, points** (per check only its best finding counts):
     - *Evolution:* ingredient or max level with all ingredients 3, max level with ingredients
       still missing 2. Only evolutions that still fit into your slots count: a union needs a
       slot for each of its weapons at once (Spellstrom three: with one weapon slot left,
       Spellstream gets no points for it). *A step later* (not "evolution first"): an
       ingredient for the evolution after the next one, up to two steps on ("later for Million
       Cut": Valmanway while you have the Knife, which first becomes Thousand Edge; "later for
       Argent Flow": Torrona's Box with Silver Wind), or for an evolved weapon your next
       evolution needs (Whip and Hollow Heart for Bloody Tear, which Fuwalafuwaloo needs next
       to Vento Sacro): 2, for the third evolution 1.5; a level such an evolution still needs for an item you have: 1. Items
       for these evolutions also count as what "your build still wants" below. *Pairing:*
       evolves with items you have 2, with items your build still wants 1.
     - *Later evolutions of a new weapon:* each evolution after its first, up to the third, that
       fits into your slots next to what your other weapons need: 0.5, or 1 if you have its other
       ingredients already ("possible later: Argent Flow" for Silver Wind with Torrona's Box); at
       most 1.
     - *Character:* the app's recommendation, core/good/optional = 4/3/2, the strongest check after
       evolutions: a good recommendation alone is an A. A recommended evolved weapon counts for
       the weapons it comes from (Thousand Edge recommended: Knife counts as recommended), unless
       you already have it (the Axe leads nowhere while you have Death Spiral).
     - *Bonus:* what the character's own bonus does, read by hand from its bonus text
       (`src/data/character-profiles.json`, one line per character). A weapon affected by a stat
       the bonus raises: 1 per stat, at most 2 ("bonus: Amount" for Gennaro's extra projectile;
       Might and Cooldown don't count, they help every weapon); one affected by a stat the
       character lacks: -1 ("weakness: Speed"). A weapon the bonus names, because the character
       is adept with it or the ability triggers it: 3 ("character ability", Zephyr and knives).
       An item that feeds the ability: 2 ("ability: Cooldown" for Space Dude, "ability:
       Recovery" for overheal abilities); one that makes up for a weakness: 1 ("offsets: Max
       Health" for Poe); one whose stats do nothing for the character: -2 ("no effect: Armor"
       for characters who can't be damaged), unless an evolution or the build wants it. The
       items for the ability and the weakness, and the weapons the bonus names, also count as
       what "your build still wants" below.
     - *Build:* a weapon is affected by stats your items raise (the wiki's "Stats and passive
       items" table, the app's `affectedBy`; otherwise the stats its level-ups raise in the
       game's data): 1 per item you have ("uses Bracer, Duplicator"), 0.5 per item your build
       still wants ("fits the build: Spellbinder"), half that for Spinach and Empty Tome,
       because Might and Cooldown affect almost every weapon. An item raises a stat that affects
       your weapons: 1 per weapon you have ("boosts Knife"), 0.5 per recommended weapon. At most
       3. "Your build still wants" means the character's recommended items and the partners for
       your weapons' evolutions, so with few items the plan counts, and the more you have, the
       more your actual build counts. Which stat an item raises comes from the app's data
       (`src/data/stat-items.json`) and the game's data.
     - *Community* tier lists (`src/data/community-tiers.json`): tier 1/2/3 = 2/1.5/1. A weapon
       also counts with the tier of what it evolves into, unless that evolution already counted.
     - *Slots:* a new weapon or item that would leave no room for the weapons or items your
       weapons still need for their next evolution (e.g. Ebony Wings for Peachone's union; a
       partner that is an evolved weapon, like Bloody Tear, counts as its base weapon, and needs
       no slot if you have that, but the item it is made with does): -2 ("no room left for Hollow
       Heart"); one that would leave no room for the second and third evolutions of your weapons
       (the ones the overlay shows after "then:"): -1 ("later no room for Valmanway"). Next
       evolutions get their slots first, then second, then third ones; what doesn't fit is not
       kept free. Unions of weapons you already have free slots, which count for the later
       evolutions. A new weapon whose own evolution item would find
       no room: -1; a new weapon that evolves only in unions whose other weapons would find no
       room: -1 ("no room for SpellStream, SpellStrike"); a new weapon or item that takes the
       last slot of its kind without being worth it (it brings no evolution closer, isn't a
       core or good recommendation, and a weapon doesn't pair with your items or evolve later,
       an item isn't one your build wants): -1 ("last
       weapon slot", "last item slot"); upgrading something you have when that kind has two
       slots left: +0.5, at most one: +1 ("no new slot"). Only the first that applies counts.
       Characters with extra slots aren't known yet, the check assumes 6.

     From 3 points A, from 2 B, from 1 C, below D. At equal points a recommended choice comes first
     (core before good before optional).
  3. Where the wiki clearly advises against a choice for the character (the app's "Better
     avoid", e.g. Empty Tome for Babi-Onna, who ignores Cooldown), it gets a D with the reason
     ("avoid: ...") and comes last.

  **D** otherwise means the data knows no fit, which doesn't make it a bad choice. **?** means
  the game offers something the app's data doesn't have yet. Collapsed, the overlay doesn't show
  the grades. Can be turned off with `LevelUpGrades`. The stats are read together with the
  images a few seconds into a run, also when `Icons` is off.
- **Minimap (prototype):** a small map in the top right corner with you in the middle and the
  stage items, relics, chests and other pickups around you, with their own sprites from the game
  (coloured squares if a sprite can't be read: chests gold, relics violet, others blue). Enemies
  are small red dots, bosses have their own sprite and are drawn larger. In co-op the other
  players appear with their character, as large as bosses (setting `Friends`, default on; a
  character on your own position is left out, and so are followers such as the enemies Siugnas
  turns into allies, which always stay near you). A
  faint frame marks the visible screen. Items, bosses and other players beyond the map's range
  sit at its edge, so their direction stays visible; enemies there are left out. Experience gems
  are left out too. Apart from the stage map image (below), it shows no walls or paths, like the
  game's own pause map (relic Milky Way Map). The items come from the game's
  `MapManager.GetAllWorldItems()`, the treasure chests in the scene and, searched every three
  seconds, all other pickups lying in the scene: the items a stage starts with and portals are
  not in that list. Where the pause map has its own symbol for a pickup (e.g. portals), that
  symbol is drawn. The enemies come from the stage's list of spawned enemies. Drag the map with
  the mouse like the overlay (the position is saved), F9 puts both back. F8 shows and hides it
  (see above). **F7** opens its menu below the map (and shows the map if F8 had hidden it). A
  click on a button (mouse, touch or trackpad) changes the setting right away and saves it.
  Without a mouse, one key is enough (e.g. F7 on a Steam Deck back button): **tap F7** to move the
  gold highlight to the next button, **hold F7** for half a second to press the highlighted one.
  The buttons:
  `Gegner: alle/Bosse/aus` (enemies: all, only bosses, none), `Truhen` (chests), `Relikte/Items`
  (relics and stage items such as weapons, coffins, merchants), `Kleinkram` (small pickups:
  food, rosaries, vacuums... per the game's own list for its pause map, plus a list of our own),
  `Münzen` (everything that gives gold: coins, coin bags, gold piles, Gilded Clovers; off by
  default), `Größe -/+` (size), `Reichweite -/+` (range), `Kartenbild` (stage map image, see
  below), `Position zurücksetzen` (reset the map's position) and `Schließen` (close the menu).
- **Stage map image on the minimap:** on stages where the game's pause map shows a picture of
  the stage (e.g. after picking up the stage's map), the minimap shows the part of it around
  you, behind the symbols. Where the world lies on that picture is computed by the game and
  can't be read, so the plugin learns it: open the pause menu's map twice, at places at least
  half a screen apart both left/right and up/down (e.g. once far top left, once far bottom right),
  and stand still for a moment while it is open. Each opening gives one sample: your position and
  where the game puts your marker on the picture. This also works in online co-op, where the game
  keeps running behind the menu; if you move while the map is open, that opening doesn't count.
  In online co-op the minimap follows your own character (the one the camera follows), not
  player 1. The samples are saved per picture in
  `BepInEx/config/de.cheatsheet.vs.bridge.stagemaps.json`, so each stage is learned only once;
  more openings make it more precise, a wrong sample is left out.
  In the F7 menu the button says `Kartenbild (lernt)` while learning and `Kartenbild (keins)` if
  the stage has no picture (yet). Delete the file to learn again. Section `Minimap` in the
  settings. The minimap shows even without the Milky Way Map relic; turn it off with
  `Enabled = false` if that feels like cheating.
- **Update notice** (optional, off by default): once per game start the mod asks GitHub whether
  there is a newer version and then says so below the overlay's title bar. It never downloads
  anything; see "Update" above for the other ways you learn about new versions.
- also serves the run locally at `http://127.0.0.1:47321` so the
  cheatsheet app can pick it up.

The names and evolutions in the overlay come from the app's data
(`scripts/export-mod-data.mjs` writes `cheatsheet-data.json` next to the DLL during the build).

The plugin does not change anything in the game. It only reads and only listens on `127.0.0.1`,
so it cannot be reached from outside. Websites in your browser can only read the run if they
are on the `AllowedOrigins` list (by default the published app) or are served by this PC, such
as the app's dev server.

*Prototype: the plugin finds the game's objects by the names of their fields, taken from
community documentation and the decompiled code used by the mods
[VSEvolutionHelperEx](https://github.com/n3rdyguy/VSEvolutionHelperEx) and
[jev_vampire_survivors](https://github.com/oldmoldycake/jev_vampire_survivors). The overlay and
the minimap work in the game (game version 1.16, Steam Deck; not yet tested with 1.17). A game
update can rename fields; then something stays empty, and `/debug` shows the current names (see "Testing").*

## Requirements

- Vampire Survivors 1.17.x (Unity 6000.3, IL2CPP)
- [BepInEx 6.0.0-be.794](https://builds.bepinex.dev/projects/bepinex_be) or newer, package
  `BepInEx-Unity.IL2CPP-win-x64`. Older builds such as be.788 crash the game since its update
  1.17. Older MelonLoader guides no longer apply since game version
  1.16.
- .NET SDK 6 or newer and Node.js, only if you build the plugin yourself. The build scripts for
  Windows and Linux download them if they are missing.

## Installing BepInEx

The build scripts do this for you: `mod\build-windows.cmd` on Windows, `mod/build-linux.sh` on
Linux and the Steam Deck (see "Building"). By hand:

1. Extract the ZIP into the game folder (where `VampireSurvivors.exe` is). When replacing an
   older BepInEx, also delete the folder `BepInEx/interop`.
2. Start the game once. The first start takes a few minutes because BepInEx generates the
   interop files in `BepInEx/interop`. Then close the game.

**Uninstall:** see "Installation" at the top.

## Installing the plugin from a release

No build tools needed. Releases are on the project's
[Releases page](https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/releases);
there is none yet, so for now build the plugin with the script for your system (below).

1. Download `VSCheatsheetBridge-<version>.zip` from the newest release. Its notes say which
   game version it was built for.
2. Close the game and extract the ZIP into the game folder (where `VampireSurvivors.exe` is).
   The files land in `BepInEx/plugins/VSCheatsheetBridge/`.
3. Start the game and begin a run.

**Update:** extract the new ZIP over the old files. **Remove the plugin only:** delete the
folder `BepInEx/plugins/VSCheatsheetBridge/`.

If there is no release for your game version, build the plugin yourself as described below.

## Building

On Linux, including the Steam Deck, use the build script, see "Building on Linux (also Steam
Deck)" below. On Windows, use `mod\build-windows.cmd`, see "Building on Windows".

### Building on Windows

`mod\build-windows.cmd` sets everything up, builds the plugin and copies it into the game.
Nothing to install by hand.

1. Download the project from GitHub (Code → Download ZIP) and extract it.
2. Close the game, open the extracted folder and double-click `mod\build-windows.cmd`. If Windows
   warns about a file from the internet, choose "Run anyway" / "Run".
3. Answer its questions with Enter (yes). When it asks, close the game.

The script finds the game in your Steam libraries (also on other drives). Otherwise pass the
game folder: `mod\build-windows.cmd "D:\SteamLibrary\steamapps\common\Vampire Survivors"`.
If BepInEx is missing (or was extracted into a subfolder, or `winhttp.dll` is missing) or older
than 6.0.0-be.794, it offers to install BepInEx 6.0.0-be.794 from builds.bepinex.dev, checked
against a fixed checksum; files already there are replaced, except `doorstop_config.ini`, plugins
and settings stay, and an old `BepInEx/interop` is deleted so the next start makes it anew. If the game has not been started with BepInEx yet, it offers to start it once
through Steam, waits until BepInEx has prepared it (a few minutes) and asks you to close it; it
never closes the game itself. If the .NET SDK or
Node.js are not installed, it downloads them into `%LOCALAPPDATA%\vs-cheatsheet-build` (the .NET
SDK with Microsoft's install script, Node.js from nodejs.org, checked against its published
checksum); nothing is installed system-wide, delete that folder to remove it. The build output
goes there too (`build\bin`, `build\obj`), not into the extracted folder, so the script also works
when that folder is in Documents or on the Desktop with Controlled Folder Access switched on
(see below). At the end it checks that the plugin arrived in the game; the release ZIP is in
`%LOCALAPPDATA%\vs-cheatsheet-build\build\release\`.

By hand, with the .NET SDK and Node.js installed:

```bash
dotnet build mod/VSCheatsheetBridge -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Vampire Survivors"
```

Alternatively set the environment variable `VS_GAME_DIR`. The build copies the DLL straight to
`BepInEx/plugins/VSCheatsheetBridge/`, if `BepInEx/plugins` exists. While the
game is running the DLL is locked, and the build only reports a warning. Close the game, build
again, start the game.

**Controlled Folder Access:** if Windows Security's ransomware protection ("Controlled folder
access") is on, Windows keeps `dotnet.exe` and `node.exe` from writing into Documents, the
Desktop, Pictures and the other protected folders. A build by hand of a project in such a folder
then fails with odd errors: NuGet's `Could not find file '...\obj'`, or `EBADF`/`ENOENT` from
`export-mod-data.mjs`. Windows Security shows "Unauthorized changes blocked". Either use
`mod\build-windows.cmd`, which builds outside the project; or put the project in a folder that
is not protected (e.g. `C:\Projects`); or send the build output elsewhere:
`-p:BaseOutputPath=C:/Temp/vscb/bin/ -p:BaseIntermediateOutputPath=C:/Temp/vscb/obj/`. Allowing
`dotnet.exe` and `node.exe` under Ransomware protection → "Allow an app through Controlled
folder access" works too.

### Building on Linux (also Steam Deck)

`mod/build-linux.sh` sets the game up, builds the plugin on Linux, for example on the Steam
Deck itself, and copies it into the game. No Windows PC is needed.

1. Download the project from GitHub (Code → Download ZIP) and extract it, for example into
   `Downloads`.
2. Close the game. Open a terminal (on the Steam Deck in Desktop Mode: Konsole) and run the
   commands below. Answer its questions with Enter (yes); when it asks, close the game.

   ```bash
   cd ~/Downloads/vampire-survivors-cheatsheet-main
   bash mod/build-linux.sh
   ```

The script finds the game in your Steam libraries, also on an SD card. Otherwise pass the game
folder: `bash mod/build-linux.sh "/path/to/Vampire Survivors"`. Before building it sets up what
is missing, each step after asking:

- **BepInEx** missing (or extracted into a subfolder, or `winhttp.dll` missing) or older than
  6.0.0-be.794: it installs BepInEx 6.0.0-be.794 from builds.bepinex.dev, checked against a fixed
  checksum. Files already there are replaced, except `doorstop_config.ini`; plugins and settings
  stay, an old `BepInEx/interop` is deleted so the next start makes it anew.
- **Proton doesn't load BepInEx**: Proton needs `winhttp=native,builtin`. If neither the launch
  option is set in Steam nor the game's Proton prefix has it, the script can add it to the
  prefix (`steamapps/compatdata/1794680/pfx/user.reg`, as winecfg or protontricks would; the old
  file is kept as `user.reg.vs-cheatsheet.bak`). Otherwise set the launch option yourself (see
  "Linux and Steam Deck with Proton").
- **The game never ran with BepInEx**: it starts the game once through Steam, waits until
  BepInEx has prepared it (a few minutes) and asks you to close it; it never closes the game
  itself.

It needs an internet connection. If the .NET SDK or Node.js are not installed, it downloads them
into `~/.cache/vs-cheatsheet-build`: the .NET SDK with Microsoft's install script, Node.js from
nodejs.org, checked against its published checksum. Together with the build's caches this takes
about 1 GB. .NET telemetry is turned off. Nothing is installed system-wide: delete that folder
to remove all of it.

At the end the plugin is in the game and the release ZIP in `mod/release/`.

### Making a release

The build needs files from a game installation, so GitHub cannot build the plugin by itself.
A release is built on a PC with the game and uploaded by hand:

1. Set the new version in `<Version>` in `VSCheatsheetBridge.csproj`. The plugin and the name
   of the ZIP take it from there.
2. Build with `mod\build-windows.cmd` on Windows, `mod/build-linux.sh` on Linux, or
   `dotnet build` with `-c Release` as shown above. Besides copying the plugin into the game, this
   writes `mod/release/VSCheatsheetBridge-<version>.zip`.
3. Start the game and check that the overlay works.
4. On GitHub, open Releases → Draft a new release. Create the tag `mod-v<version>`, upload the
   ZIP, name the game version in the notes and publish.

## Linux and Steam Deck with Proton

The plugin runs on the Steam Deck (SteamOS 3, a Linux based on Arch Linux): overlay, minimap and
stage map image were used there in the game. Other Linux systems with Steam and Proton work the
same way, but have not been tried. Whether every step below fits every setup is not confirmed,
and `mod/build-linux.sh` may still need fixes. The steps assume that Steam runs the Windows version of the game through
Proton, which is the case if the game folder contains `VampireSurvivors.exe`. Then the
same `win-x64` BepInEx package and the same plugin files are used as on Windows.

`mod/build-linux.sh` can do steps 2 to 4 for you, step 3 by putting the same setting into the
game's Proton prefix instead of the launch option; see "Building on Linux (also Steam Deck)".
By hand:

1. In Steam (on the Steam Deck in Desktop Mode), right-click the game → Manage → Browse local
   files to open the game folder.
2. Extract the BepInEx ZIP into the game folder, as on Windows.
3. Let Proton load BepInEx: right-click the game → Properties → General → Launch Options, and
   enter `WINEDLLOVERRIDES="winhttp=n,b" %command%`
4. Start the game once and wait for BepInEx to generate the interop files, then close it.
5. Install the plugin in one of these ways:
   - Extract the release ZIP into the game folder, see "Installing the plugin from a release".
   - Build it on the Deck itself with `mod/build-linux.sh`, see "Building on Linux or the Steam
     Deck".
   - Build it on a Windows PC and copy the folder `BepInEx/plugins/VSCheatsheetBridge/` to the
     same place in the game folder on the Deck. Use the same game version on both devices,
     because the plugin is built against the game's files.

Things to know:

- The overlay is visible by default, so it needs no key. F7, F8 and F9 need a keyboard, or a
  button bound to these keys in Steam's controller settings (e.g. the back buttons L4, R4, L5).
  With F7 on a back button, the whole minimap menu works without touch: tap to move, hold to press.
  The positions can also be set with `X` and `Y` in the config file.
- Keys, clicking and dragging use Windows functions (`user32.dll`). Proton provides them, but
  whether they behave the same there is not confirmed. If they fail, the overlay, the minimap
  and the server keep working and only the keys, collapsing, dragging and the clicks in the
  minimap's menu stop. The config file has every setting (`Collapsed` collapses the overlay
  without a mouse).
- The app can only take the run from the game in a browser on the same device, because the
  plugin only listens on `127.0.0.1`.

## Testing

Without the game: `mod/harness/` compiles the plugin against stand-ins and tests the minimap
reader, the stage map image, the level-up grades, the update check and the F7 menu keys on any
PC, and compares the results with the expected ones (`bash mod/harness/check.sh`), see
[`harness/README.md`](harness/README.md). GitHub runs the same check, plus a check of the install
scripts, on every change to the mod (`.github/workflows/mod.yml`).

In the game: start it, begin a run, then:

```bash
curl http://127.0.0.1:47321/state
```

| Path | Content |
|---|---|
| `/state` | current run as JSON |
| `/events` | Server-Sent Events: new state on every change |
| `/debug` | field names of the game objects, in case something stays empty after an update (`levelUpPage` and `levelUpItem` appear once a level-up screen was open, `mapManager` and `worldItem` once the minimap found the game's map data, `scenePickup` once it found pickups in the scene, `stage` and `enemy` once it read the enemies) |

Example for `/state`:

```json
{"v":1,"plugin":"0.17.0","inRun":true,"time":1731600000000,
 "players":[{"index":0,"character":"ANTONIO",
   "weapons":[{"type":"WHIP","level":3}],
   "passives":[{"type":"MAXHEALTH","level":1}]}]}
```

While the level-up screen is open, the player it belongs to also has `"offers":["POWER","GARLIC"]`:
the weapons and items on its cards. The first three level-ups of a game session are also
written to the log (`[LevelUp] P1 offered: ...`).

The names are the game's internal IDs (`WHIP`, `MAXHEALTH` for Hollow Heart). They are listed
in the infobox of every wiki page (field `id`). The app stores them in its data as
`gameIds` (see `tools/wiki-import/game_ids.py`) and uses them to map `MAXHEALTH` to its entry
`hollow-heart`.

Testing the minimap: during a run the log should show `[Minimap] MapManager: ...` (the types
found), `[Minimap] found the game's MapManager` and a line like `[Minimap] 12 world items,
1 chests: RELIC 1, ...`. Once there are 20 enemies, once per run: `[Minimap] 85 enemies, 0 bosses:
BAT 60, ...` (the most common enemy types), and `[Minimap] boss on the stage: ...` for each boss.
`[Minimap] small pickups per the game: ...` lists what the game counts as small pickups.
15 seconds into each run: `[Minimap] pickups from the map's list: ...; more in the scene: ...`
(which pickups come from where) and the stage's, pause map's and game manager's members with
names like item, pickup, portal, token or event. If something is still missing on the map, these
lines show where the game keeps it.
Stage map image: `[StageMap] map image <name>@<size>, ...` once the stage has one, then
`[StageMap] shown by image ...` when the pause map is open, `[StageMap] sample 1: world (x, y)
-> image (u, v)` per opening and `[StageMap] ... learned from 2 of 2 samples, largest error ...`;
`[StageMap] you moved while the map was open` means that opening didn't count. Warnings with
`stagemap:` say where it stops (no image found in the pause map, marker missing). In online
co-op, `[Players] online co-op: you are player N` names the character the map and the overlay follow.
If the map or the enemies stay empty, these lines and `/debug` show where it stops.

Update check (only with `CheckForUpdates = true`): `[Update] up to date (…)`, `[Update] VS Cheatsheet Bridge … is available (you have
…)` with the download link, or `[Update] could not check …` (offline, or GitHub not reachable).

Plugin messages are written to `BepInEx/LogOutput.log`.

## Settings

`BepInEx/config/de.cheatsheet.vs.bridge.cfg` (created on the first start with the plugin):

- `Port`: default `47321`
- `AllowedOrigins`: websites that may read the run, separated by commas, default
  `https://brombeerstrauss.github.io` (the published app). Add your own address here if you
  host the app somewhere else. Pages served by this PC (`localhost`) are always allowed.
- `IntervalMs`: how often the run is read, default `500`
- Section `Overlay`: `Language` (`auto` = like the game, `de` or `en`; default `auto`), `Visible`,
  `Collapsed` (only the title bar), `ToggleKey` (default `F8`), `ResetKey` (default `F9`), `Icons`,
  position `X`/`Y` and `Width` as a fraction of the screen (the width grows by itself for long
  names, up to 0.26), `Opacity`, `FontScale`, `ShareCoopPassives`, `ShowTeammates` (co-op: also
  the other players' evolutions and grades, default off), `LevelUpGrades` (grades on the
  level-up screen, default on), `NextSteps` (the "Next up" list, default on), `UnlockHints` (how to get what level-ups
  don't offer, default on), `CheckForUpdates` (ask GitHub once per game start whether there is
  a newer version, default off; the request shows GitHub your IP address and when you play)
- Section `Minimap`: `Enabled` (default on), `Size` (fraction of the screen height, default 0.24),
  position `X`/`Y` (fractions of the screen, default top right), `Range` (from you to the map's
  edge in half screen widths, default 4), `Opacity`, `Enemies` (`all`, `bosses` or `off`, default
  `all`), `Chests`, `Relics`, `Minor` (small pickups; all three default on), `Coins` (everything that
  gives gold, default off), `Friends` (other players in co-op, default on), `IconSize` (size of
  the symbols as a fraction of the map, default 0.13), `StageMap` (stage
  map image behind the map, default on), `MenuKey` (default
  `F7`; tap: open the menu, then next button; hold: press the highlighted button), `Visible` (switched with F8), `IntervalMs` (how often it updates, default 200). Size,
  range, position and what the map shows can also be changed in the F7 menu.

Older versions of the plugin wrote `Language = de` or `Language = en` into the config file. Set
it to `auto` if the overlay should follow the game's language.
