# Test harness for the plugin

Compiles the plugin's sources (`../VSCheatsheetBridge/*.cs`) against small stand-ins for
BepInEx, Il2CppInterop, Unity, TextMeshPro and the game (`Stubs.cs`, `FakeGame.cs`), so the
logic can be tested on any PC without the game. Drawing (Canvas, images) is not tested: the
stand-ins return nothing there.

Needs the .NET SDK 8 or newer (and Node.js for the grading test's data).

```bash
cd mod/harness
dotnet run -- minimap   # minimap reader: items, scene pickups, chests, coins, enemies, bosses, friends, groups, F8 cycle, menu steps
node ../../scripts/export-mod-data.mjs cheatsheet-data.json   # once, and after data changes
dotnet run -- grading   # level-up grades for a few characters and builds
dotnet run -- stagemap  # learning where the world lies on a stage's map image, and the part the minimap shows
dotnet run -- menukey   # F7 menu without a mouse: tap and hold on one key, stepping through the buttons
dotnet run -- update    # update check: version from the project file, comparing versions ("update live" also asks GitHub)
```

To run all tests and compare their output with `expected/<test>.txt`:

```bash
bash mod/harness/check.sh   # after the node command above, from the project folder
```

A difference means the plugin's logic now behaves differently. If that is intended, write the
new output (`dotnet run -- <test> > expected/<test>.txt`) and commit it with the change. GitHub
runs the same check on every change to the mod (`.github/workflows/mod.yml`).

When the plugin uses a new Unity, BepInEx or game member, add it to `Stubs.cs` or
`FakeGame.cs`, otherwise the harness does not compile. Names in `FakeGame.cs` follow the game's
(e.g. `GM.Core`, `Stage._spawnedEnemies`), because the plugin finds them by reflection.
