using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace VSCheatsheetBridge;

// Reads the current run (character, weapons, passive items), shows in game what each weapon
// still needs for its next evolution, grades the choices on the level-up screen, shows a
// minimap (items, chests, portals, enemies, bosses, co-op friends, the stage's map image), and
// also serves the run to the cheatsheet app via http://127.0.0.1:<port>. The plugin does not
// change anything in the game itself.
[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "de.cheatsheet.vs.bridge";
    public const string Name = "VS Cheatsheet Bridge";
    public const string Version = BuildInfo.Version; // <Version> in VSCheatsheetBridge.csproj

    internal static ManualLogSource Logger;
    internal static StateServer Server;
    internal static float IntervalMs;
    internal static EvolutionAdvisor Advisor;

    internal static ConfigEntry<bool> OverlayVisible;
    internal static ConfigEntry<bool> OverlayCollapsed;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<KeyCode> ResetKey;
    internal static ConfigEntry<float> OverlayX;
    internal static ConfigEntry<float> OverlayY;
    internal static ConfigEntry<float> OverlayWidth;
    internal static ConfigEntry<float> OverlayOpacity;
    internal static ConfigEntry<float> FontScale;
    internal static ConfigEntry<bool> ShareCoopPassives;
    internal static ConfigEntry<bool> ShowTeammates;
    internal static ConfigEntry<bool> Icons;
    internal static ConfigEntry<bool> LevelUpGrades;
    internal static ConfigEntry<bool> NextSteps;
    internal static ConfigEntry<bool> UnlockHints;
    internal static ConfigEntry<bool> CheckForUpdates;
    internal static ConfigEntry<bool> MinimapEnabled;
    internal static ConfigEntry<bool> MinimapVisible;
    internal static ConfigEntry<float> MinimapSize;
    internal static ConfigEntry<float> MinimapX;
    internal static ConfigEntry<float> MinimapY;
    internal static ConfigEntry<float> MinimapRange;
    internal static ConfigEntry<float> MinimapOpacity;
    internal static ConfigEntry<string> MinimapEnemies;
    internal static ConfigEntry<bool> MinimapChests;
    internal static ConfigEntry<bool> MinimapRelics;
    internal static ConfigEntry<bool> MinimapMinor;
    internal static ConfigEntry<bool> MinimapCoins;
    internal static ConfigEntry<bool> MinimapFriends;
    internal static ConfigEntry<KeyCode> MenuKey;
    internal static ConfigEntry<bool> MinimapStageMap;
    internal static ConfigEntry<float> MinimapIconSize;
    internal static float MinimapIntervalMs;

    public override void Load()
    {
        Logger = Log;
        ConfigEntry<int> port = Config.Bind("Server", "Port", 47321,
            "Port on 127.0.0.1 where the app queries the run.");
        ConfigEntry<string> origins = Config.Bind("Server", "AllowedOrigins", "https://brombeerstrauss.github.io",
            "Websites that may read the run, separated by commas. Pages served by this PC (localhost) are always allowed.");
        ConfigEntry<int> interval = Config.Bind("Server", "IntervalMs", 500,
            "How often the run is read (milliseconds).");
        ConfigEntry<string> language = Config.Bind("Overlay", "Language", "auto",
            "Overlay language: auto (same as the game), de or en. Weapon and item names come from the game when it runs in this language.");
        OverlayVisible = Config.Bind("Overlay", "Visible", true, "Show the overlay on startup.");
        OverlayCollapsed = Config.Bind("Overlay", "Collapsed", false,
            "Only show the title bar. In the game, click the title bar to collapse or expand the overlay.");
        ToggleKey = Config.Bind("Overlay", "ToggleKey", KeyCode.F8,
            "Key to show and hide the overlay and the minimap, in turn: both, nothing, only the overlay, only the map.");
        ResetKey = Config.Bind("Overlay", "ResetKey", KeyCode.F9, "Key to put the overlay and the minimap back to their default positions.");
        OverlayX = Config.Bind("Overlay", "X", 0.005f, "Left edge, fraction of the screen width (0 to 1). Saved when dragging with the mouse.");
        OverlayY = Config.Bind("Overlay", "Y", 0.11f, "Top edge, fraction of the screen height (0 to 1). Saved when dragging with the mouse.");
        OverlayWidth = Config.Bind("Overlay", "Width", 0.19f,
            "Width, fraction of the screen width. Grows by itself for long names (up to 0.26), longer names wrap.");
        OverlayOpacity = Config.Bind("Overlay", "Opacity", 0.6f, "Background opacity (0 to 1).");
        FontScale = Config.Bind("Overlay", "FontScale", 1f, "Font size (1 = default).");
        ShareCoopPassives = Config.Bind("Overlay", "ShareCoopPassives", true,
            "Co-op: other players' passive items count toward your own evolutions.");
        ShowTeammates = Config.Bind("Overlay", "ShowTeammates", false,
            "Co-op: also show the other players' evolutions and level-up grades. Off: only your own character's " +
            "(online the one your camera follows, on one screen player 1).");
        Icons = Config.Bind("Overlay", "Icons", true, "Show game images in the overlay (off: text abbreviations only).");
        LevelUpGrades = Config.Bind("Overlay", "LevelUpGrades", true,
            "On the level-up screen, grade the offered weapons and items from A+ (best fit) to D (no fit known) " +
            "for your character and your current weapons and items.");
        NextSteps = Config.Bind("Overlay", "NextSteps", true,
            "List the up to three weapons and items to go for next, with the reason (while the level-up screen is closed).");
        UnlockHints = Config.Bind("Overlay", "UnlockHints", true,
            "Say how to get weapons and items you still need that level-ups don't offer, e.g. because they are not unlocked yet.");
        CheckForUpdates = Config.Bind("Overlay", "CheckForUpdates", false,
            "Once per game start, ask GitHub whether there is a newer version of this mod and say so in the overlay. " +
            "Off by default: the request shows GitHub your IP address and when you play. Nothing is downloaded. " +
            "Without it, the install scripts and the cheatsheet app (when connected) still tell you about new versions.");
        MinimapEnabled = Config.Bind("Minimap", "Enabled", true,
            "A small map around you: items, chests, portals, enemies, bosses, co-op friends and the stage's map image. " +
            "F8 switches overlay and map (see ToggleKey), F7 opens its menu, drag it with the mouse, F9 puts it back. Off: no map at all.");
        MinimapVisible = Config.Bind("Minimap", "Visible", true, "Show the map on startup (F8 switches it, see ToggleKey).");
        MinimapSize = Config.Bind("Minimap", "Size", 0.24f, "Size, fraction of the screen height. Also changed in the map's menu (MenuKey).");
        MinimapX = Config.Bind("Minimap", "X", 0.76f, "Left edge, fraction of the screen width (0 to 1). Saved when dragging with the mouse.");
        MinimapY = Config.Bind("Minimap", "Y", 0.02f, "Top edge, fraction of the screen height (0 to 1). Saved when dragging with the mouse.");
        MinimapRange = Config.Bind("Minimap", "Range", 4f,
            "How far the map reaches from you to its edge, in half screen widths. Items, bosses and other players further away " +
            "sit at the edge, enemies there are left out. " +
            "Also changed in the map's menu (MenuKey).");
        MinimapOpacity = Config.Bind("Minimap", "Opacity", 0.55f, "Background opacity (0 to 1).");
        MinimapIconSize = Config.Bind("Minimap", "IconSize", 0.13f,
            "Size of the item, chest and boss symbols, fraction of the map's size (0.04 to 0.3). Symbols beyond the range are smaller.");
        MinimapEnemies = Config.Bind("Minimap", "Enemies", "all",
            "Enemies on the map: all (red dots, bosses with their image), bosses (only bosses) or off. " +
            "Also switched in the map's menu (MenuKey).");
        MinimapChests = Config.Bind("Minimap", "Chests", true, "Show treasure chests.");
        MinimapRelics = Config.Bind("Minimap", "Relics", true, "Show relics and stage items (weapons, coffins, merchants...).");
        MinimapMinor = Config.Bind("Minimap", "Minor", true, "Show small pickups (food, rosaries, vacuums...).");
        MinimapFriends = Config.Bind("Minimap", "Friends", true,
            "In co-op, show the other players: their character, as large as bosses, at the map's edge when they are further away.");
        MinimapCoins = Config.Bind("Minimap", "Coins", false,
            "Show everything that gives gold: coins, coin bags, gold piles and Gilded Clovers.");
        MinimapStageMap = Config.Bind("Minimap", "StageMap", true,
            "Show the stage's map image (the one the game's pause map shows, e.g. after picking up a stage's map) behind the map. " +
            "It is learned once per stage: open the pause menu's map twice, standing still, at places at least half a screen apart " +
            "left/right and up/down (also in online co-op, where the game keeps running).");
        StageMap.FilePath = Path.Combine(Path.GetDirectoryName(Config.ConfigFilePath) ?? ".", Guid + ".stagemaps.json");
        MenuKey = Config.Bind("Minimap", "MenuKey", KeyCode.F7,
            "Key for the map's menu (what it shows, size, range, position): tap to open it and then to move to the next button, " +
            "hold half a second to press the highlighted button. Or click the buttons with the mouse or by touch.");
        ConfigEntry<int> mapInterval = Config.Bind("Minimap", "IntervalMs", 200, "How often the map is updated (milliseconds).");
        MinimapIntervalMs = Math.Max(50, mapInterval.Value);
        IntervalMs = Math.Max(100, interval.Value);

        string dataPath = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? ".", "cheatsheet-data.json");
        try
        {
            Advisor = new EvolutionAdvisor(CheatsheetData.Load(dataPath), language.Value);
        }
        catch (Exception ex)
        {
            Logger.LogError($"Overlay data is missing ({dataPath}): {ex.Message}");
        }

        Server = new StateServer(port.Value, origins.Value, Logger);
        Server.Start();

        if (CheckForUpdates.Value) UpdateCheck.Start(Version);

        ClassInjector.RegisterTypeInIl2Cpp<BridgeBehaviour>();
        AddComponent<BridgeBehaviour>();
        Logger.LogInfo($"{Name} {Version} running on http://127.0.0.1:{port.Value}/state, show/hide overlay and map with {ToggleKey.Value}, map menu with {MenuKey.Value}, " +
            "click its title bar to collapse/expand, drag it with the left mouse button");
    }

    public override bool Unload()
    {
        Server?.Stop();
        return true;
    }

    /// <summary>Setting Minimap.Enemies as "all", "bosses" or "off".</summary>
    internal static string EnemyMode()
    {
        string v = (MinimapEnemies?.Value ?? "all").Trim().ToLowerInvariant();
        return v == "bosses" || v == "off" ? v : "all";
    }

    /// <summary>Enemies on the map in turn: all -> bosses -> off -> all.</summary>
    internal static void NextEnemyMode()
    {
        MinimapEnemies.Value = EnemyMode() switch { "all" => "bosses", "bosses" => "off", _ => "all" };
    }
}

// Unity calls Update on the main thread. The game may only be read here; the server receives
// finished JSON strings. Almost nothing runs per frame: the run is read every IntervalMs,
// the overlay (UiOverlay) is only rebuilt on changes, and Unity draws it itself.
// No OnGUI (see UiOverlay, crash in coreclr).
public class BridgeBehaviour : MonoBehaviour
{
    public BridgeBehaviour(IntPtr ptr) : base(ptr) { }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT p);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ScreenToClient(IntPtr hWnd, ref POINT p);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

    /// <summary>Pixels the mouse must move with the button held before the panel follows (below: a click).</summary>
    private const float DragThreshold = 5f;

    private bool _resetDown;
    private bool _menuOpen; // the map's menu (F7), not saved
    private readonly TapHold _menuKey = new(500);
    private bool _mouseDown;
    private bool _pressed;
    private bool _pressOnHeader;
    private bool _pressOnMap; // the press is on the minimap, not on the overlay
    private bool _dragging;
    private Vector2 _pressPos;
    private Vector2 _dragOffset;

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _next;
    private double _nextKey;
    private bool _keyDown;
    private string _key = "";
    private List<PlayerPanel> _panels;
    private bool _inRun;
    private double _runStartedAt = -1;
    private bool _dirty;
    private bool _iconsReady;
    private int _screenW, _screenH;
    private double _retryIconsAt = -1;
    private int _iconRetries;
    private readonly UiOverlay _ui = new();
    private readonly MinimapOverlay _map = new();
    private readonly List<MapPoint> _points = new();
    private double _nextMap;

    private void Update()
    {
        double now = _clock.Elapsed.TotalMilliseconds;
        if (now >= _nextKey)
        {
            _nextKey = now + 50;
            PollToggleKey();
        }
        PollDrag();
        if (now >= _nextMap)
        {
            _nextMap = now + Plugin.MinimapIntervalMs;
            UpdateMinimap(now);
        }
        if (now < _next) return;
        _next = now + Plugin.IntervalMs;
        // The update check's result (it runs in the background): log it, and show a newer version.
        if (UpdateCheck.TakeNews(out string news))
        {
            Plugin.Logger.LogInfo(news);
            _dirty = true;
        }
        try
        {
            RunSnapshot snap = RunReader.Read();
            string key = snap.ContentKey();
            Plugin.Server.Publish(key, snap.ToJson(), snap.DebugJson);
            if (snap.InRun && !_inRun) _runStartedAt = now;
            if (!snap.InRun && _inRun) { GameSprites.Reset(); MinimapReader.Reset(); RunReader.ResetOwn(); LevelUpPool.Reset(); _iconsReady = false; _menuOpen = false; }
            if (snap.InRun != _inRun) _dirty = true;
            _inRun = snap.InRun;

            // Only read the game's weapon data (images, stats for the level-up grades) once the
            // stage has surely finished loading.
            if (_inRun && (Plugin.Icons.Value || Plugin.LevelUpGrades.Value || Plugin.NextSteps.Value) && !GameSprites.Ready && now - _runStartedAt > 3000)
                GameSprites.LoadFrames();
            // With the game's data read, later evolution steps from DLCs that are not installed disappear.
            bool gameDataChanged = GameSprites.Ready != _iconsReady;
            if (gameDataChanged) { _iconsReady = GameSprites.Ready; _dirty = true; }
            if (Screen.width != _screenW || Screen.height != _screenH) { _screenW = Screen.width; _screenH = Screen.height; _dirty = true; }
            if (key != _key || gameDataChanged)
            {
                _key = key;
                _panels = Plugin.Advisor?.Build(snap, Plugin.ShareCoopPassives.Value, GameSprites.Knows, !Plugin.ShowTeammates.Value,
                    GameSprites.Ready ? LevelUpPool.Query() : null);
                _dirty = true;
            }
            // If images were missing because the game is still loading the atlas: rebuild a few times later.
            if (_retryIconsAt > 0 && now >= _retryIconsAt) { _retryIconsAt = -1; _dirty = true; }
            if (_dirty) Refresh();
        }
        catch (Exception ex)
        {
            RunReader.WarnOnce("update", ex);
        }
    }

    // The minimap moves with the player, so it updates on its own timer instead of on run changes.
    private void UpdateMinimap(double now)
    {
        try
        {
            // Learn the stage's map image from the pause map, also while the minimap is hidden.
            if (Plugin.MinimapEnabled.Value && _inRun) MinimapReader.UpdateStageMap(now);
            if (!Plugin.MinimapEnabled.Value || !Plugin.MinimapVisible.Value || !_inRun) { _map.Hide(); return; }
            if (MinimapReader.Read(_points, now, out Vector2 player, out float halfScreen)) _map.Show(player, halfScreen, _points, _menuOpen);
            else _map.Hide();
        }
        catch (Exception ex)
        {
            RunReader.WarnOnce("minimap", ex);
            _map.Hide();
        }
    }

    private void Refresh()
    {
        if (_dragging) return; // rebuild after letting go, otherwise the panel jumps back
        _dirty = false;
        if (!Plugin.OverlayVisible.Value || !_inRun) { _ui.Hide(); return; }
        _ui.Show(_panels, Plugin.OverlayCollapsed.Value);
        if (_ui.MissingIcons && _iconRetries < 6) { _iconRetries++; _retryIconsAt = _clock.Elapsed.TotalMilliseconds + 5000; }
        else if (!_ui.MissingIcons) _iconRetries = 0;
    }

    // Show/hide via the keyboard, polled directly from Windows (no Unity input needed).
    private void PollToggleKey()
    {
        try
        {
            if (!Application.isFocused) return;
            bool down = (GetAsyncKeyState(VirtualKey(Plugin.ToggleKey.Value)) & 0x8000) != 0;
            if (down && !_keyDown)
            {
                NextVisibility();
                if (!Plugin.MinimapVisible.Value) _menuOpen = false;
                _dirty = true;
                _nextMap = 0; // show or hide the map right away
                Refresh();
            }
            _keyDown = down;

            bool reset = (GetAsyncKeyState(VirtualKey(Plugin.ResetKey.Value)) & 0x8000) != 0;
            if (reset && !_resetDown)
            {
                Plugin.OverlayX.Value = (float)Plugin.OverlayX.DefaultValue;
                Plugin.OverlayY.Value = (float)Plugin.OverlayY.DefaultValue;
                Plugin.MinimapX.Value = (float)Plugin.MinimapX.DefaultValue;
                Plugin.MinimapY.Value = (float)Plugin.MinimapY.DefaultValue;
                _nextMap = 0; // move the map right away
                _dirty = true;
                Refresh();
            }
            _resetDown = reset;

            // F7: the map's menu, also without a mouse (one key, e.g. on a Steam Deck back button).
            // Tap: open the menu (and show the map if F8 had hidden it), then move to the next button.
            // Hold half a second: press the highlighted button ("Schließen" closes the menu).
            bool menu = (GetAsyncKeyState(VirtualKey(Plugin.MenuKey.Value)) & 0x8000) != 0;
            TapHold.Action action = _menuKey.Step(menu, _clock.Elapsed.TotalMilliseconds, holdAllowed: _menuOpen);
            if (Plugin.MinimapEnabled.Value && action == TapHold.Action.Hold && _map.Selected >= 0)
            {
                ClickMinimapButton(_map.Selected);
            }
            else if (Plugin.MinimapEnabled.Value && action == TapHold.Action.Tap)
            {
                if (!_menuOpen)
                {
                    _menuOpen = true;
                    Plugin.MinimapVisible.Value = true;
                    _map.SelectFirst();
                }
                else
                {
                    _map.SelectNext();
                }
                _nextMap = 0;
            }
        }
        catch (Exception ex)
        {
            RunReader.WarnOnce("key", ex);
        }
    }

    // F8 in turn: both -> nothing -> only the overlay -> only the map -> both. Without the
    // minimap (Minimap.Enabled = false) it just shows and hides the overlay.
    private static void NextVisibility()
    {
        bool overlay = Plugin.OverlayVisible.Value, map = Plugin.MinimapVisible.Value;
        if (!Plugin.MinimapEnabled.Value) { Plugin.OverlayVisible.Value = !overlay; return; }
        (overlay, map) = (overlay, map) switch
        {
            (true, true) => (false, false),
            (false, false) => (true, false),
            (true, false) => (false, true),
            _ => (true, true),
        };
        Plugin.OverlayVisible.Value = overlay;
        Plugin.MinimapVisible.Value = map;
    }

    // Mouse on the panel, read directly from Windows. Press and move: drag (the position is saved
    // to the config on release). Press and release on the title bar without moving: collapse or expand.
    private void PollDrag()
    {
        try
        {
            if ((!_ui.Visible && !_map.Visible) || !Application.isFocused) { CancelDrag(); return; }
            bool down = (GetAsyncKeyState(0x01) & 0x8000) != 0;
            if (!down && !_mouseDown) return;
            bool wasDown = _mouseDown;
            _mouseDown = down;
            if (!TryGetMouse(out Vector2 mouse))
            {
                if (!down) CancelDrag();
                return;
            }
            if (down && !wasDown)
            {
                // The overlay is drawn above the map, so it wins where both overlap.
                bool onOverlay = _ui.Visible && _ui.ScreenRect.Contains(mouse);
                _pressOnMap = !onOverlay && _map.Visible && _map.ScreenRect.Contains(mouse);
                Rect pressed = _pressOnMap ? _map.ScreenRect : _ui.ScreenRect;
                _pressed = onOverlay || _pressOnMap;
                _pressOnHeader = _pressed && !_pressOnMap && _ui.OnHeader(mouse);
                _dragging = false;
                _pressPos = mouse;
                _dragOffset = mouse - pressed.position;
            }
            else if (down && _pressed)
            {
                float dx = mouse.x - _pressPos.x, dy = mouse.y - _pressPos.y;
                if (!_dragging && dx * dx + dy * dy > DragThreshold * DragThreshold) _dragging = true;
                if (_dragging)
                {
                    Rect r = _pressOnMap ? _map.ScreenRect : _ui.ScreenRect;
                    float x = Mathf.Clamp(mouse.x - _dragOffset.x, 0f, Mathf.Max(0f, Screen.width - r.width));
                    float y = Mathf.Clamp(mouse.y - _dragOffset.y, 0f, Mathf.Max(0f, Screen.height - r.height));
                    if (_pressOnMap) _map.MoveTo(x, y);
                    else _ui.MoveTo(x, y);
                }
            }
            else if (!down && _pressed)
            {
                _pressed = false;
                if (_dragging && _pressOnMap)
                {
                    _dragging = false;
                    Plugin.MinimapX.Value = _map.ScreenRect.x / Mathf.Max(1, Screen.width);
                    Plugin.MinimapY.Value = _map.ScreenRect.y / Mathf.Max(1, Screen.height);
                    _map.EndDrag();
                }
                else if (_dragging)
                {
                    _dragging = false;
                    Plugin.OverlayX.Value = _ui.ScreenRect.x / Mathf.Max(1, Screen.width);
                    Plugin.OverlayY.Value = _ui.ScreenRect.y / Mathf.Max(1, Screen.height);
                }
                else if (_pressOnMap && _map.ButtonAt(mouse) is int button && button >= 0)
                {
                    ClickMinimapButton(button);
                }
                else if (_pressOnHeader)
                {
                    Plugin.OverlayCollapsed.Value = !Plugin.OverlayCollapsed.Value;
                    _dirty = true;
                }
                if (_dirty) Refresh();
            }
        }
        catch (Exception ex)
        {
            CancelDrag();
            RunReader.WarnOnce("drag", ex);
        }
    }

    // A click on one of the buttons in the map's menu. Every change is saved to the config.
    private void ClickMinimapButton(int button)
    {
        switch (button)
        {
            case MinimapOverlay.Enemies: Plugin.NextEnemyMode(); break;
            case MinimapOverlay.Chests: Plugin.MinimapChests.Value = !Plugin.MinimapChests.Value; break;
            case MinimapOverlay.Relics: Plugin.MinimapRelics.Value = !Plugin.MinimapRelics.Value; break;
            case MinimapOverlay.Minor: Plugin.MinimapMinor.Value = !Plugin.MinimapMinor.Value; break;
            case MinimapOverlay.Coins: Plugin.MinimapCoins.Value = !Plugin.MinimapCoins.Value; break;
            case MinimapOverlay.Smaller: Plugin.MinimapSize.Value = MinimapOverlay.NextSize(Plugin.MinimapSize.Value, -1); break;
            case MinimapOverlay.Larger: Plugin.MinimapSize.Value = MinimapOverlay.NextSize(Plugin.MinimapSize.Value, 1); break;
            case MinimapOverlay.Closer: Plugin.MinimapRange.Value = MinimapOverlay.NextRange(Plugin.MinimapRange.Value, -1); break;
            case MinimapOverlay.Further: Plugin.MinimapRange.Value = MinimapOverlay.NextRange(Plugin.MinimapRange.Value, 1); break;
            case MinimapOverlay.StageMapImage: Plugin.MinimapStageMap.Value = !Plugin.MinimapStageMap.Value; break;
            case MinimapOverlay.ResetPosition:
                Plugin.MinimapX.Value = (float)Plugin.MinimapX.DefaultValue;
                Plugin.MinimapY.Value = (float)Plugin.MinimapY.DefaultValue;
                break;
            case MinimapOverlay.Close:
                _menuOpen = false;
                break;
        }
        _nextMap = 0; // redraw right away
    }

    // Lets go without saving: the map goes back to its saved position.
    private void CancelDrag()
    {
        if (_dragging && !_pressOnMap) _dirty = true; // the overlay is rebuilt at its saved place
        _pressed = _dragging = false;
        _map.EndDrag();
    }

    // Mouse position in Unity's screen pixels, origin top left like the panel.
    private static bool TryGetMouse(out Vector2 mouse)
    {
        mouse = new Vector2(0f, 0f);
        IntPtr hwnd = GameWindow();
        if (hwnd == IntPtr.Zero || !GetCursorPos(out POINT p) || !ScreenToClient(hwnd, ref p)) return false;
        float x = p.X, y = p.Y;
        // The window can be larger than the picture Unity renders (e.g. full screen with a lower
        // resolution): convert window pixels to Unity pixels.
        if (GetClientRect(hwnd, out RECT c) && c.Right > 0 && c.Bottom > 0 && (c.Right != Screen.width || c.Bottom != Screen.height))
        {
            x *= Screen.width / (float)c.Right;
            y *= Screen.height / (float)c.Bottom;
        }
        mouse = new Vector2(x, y);
        return true;
    }

    // The game window: the active window of this thread, otherwise the foreground window if it
    // belongs to the game's process.
    private static IntPtr GameWindow()
    {
        IntPtr hwnd = GetActiveWindow();
        if (hwnd != IntPtr.Zero) return hwnd;
        hwnd = GetForegroundWindow();
        if (hwnd != IntPtr.Zero && GetWindowThreadProcessId(hwnd, out uint pid) != 0 && pid == (uint)Environment.ProcessId) return hwnd;
        return IntPtr.Zero;
    }

    private static int VirtualKey(KeyCode key)
    {
        if (key >= KeyCode.F1 && key <= KeyCode.F15) return 0x70 + (key - KeyCode.F1);
        if (key >= KeyCode.A && key <= KeyCode.Z) return 0x41 + (key - KeyCode.A);
        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return 0x30 + (key - KeyCode.Alpha0);
        return 0x77; // F8
    }
}
