// Minimap reader with fake game objects: items, chests, enemies, bosses, groups, F8 cycle,
// size and range steps.
using System;
using System.Collections.Generic;
using VampireSurvivors.Framework;
using VampireSurvivors.Objects.Pickups;
using VampireSurvivors.UI;
using VSCheatsheetBridge;

public static class MinimapTest
{
    static T At<T>(T c, float x, float y) where T : UnityEngine.Component
    {
        c.transform.position = new UnityEngine.Vector3 { x = x, y = y };
        return c;
    }

    public static void Run()
    {
        Plugin.Logger = new BepInEx.Logging.ManualLogSource();
        Plugin.LevelUpGrades = new BepInEx.Configuration.ConfigEntry<bool> { Value = false };
        Plugin.MinimapRange = new BepInEx.Configuration.ConfigEntry<float> { Value = 4f };
        Plugin.MinimapEnemies = new BepInEx.Configuration.ConfigEntry<string> { Value = "all" };
        var stage = new Stage();
        GM.Core = new GameManager { Player = At(new CharacterController(), 10, 5), Stage = stage };
        for (int k = 0; k < 25; k++) stage._spawnedEnemies.Add(At(new EnemyController { EnemyType = k % 5 == 0 ? EnemyType.LEM_SPECTRAL : EnemyType.BAT }, 10 + k, 5));
        stage._spawnedEnemies.Add(At(new EnemyController { EnemyType = EnemyType.BOSS_XLBAT, IsBoss = true }, 300, 5));
        var points = new List<MapPoint>();
        bool ok = MinimapReader.Read(points, 0, out var p0, out var h0);
        Console.WriteLine($"no map manager: {ok}, points {points.Count}, player {p0.x},{p0.y}, half screen {h0}");

        var map = new MapManager();
        map.Items.Add(At(new Pickup { PickupType = ItemType.RELIC }, 40, 5));
        map.Items.Add(At(new Pickup { PickupType = ItemType.GEM }, 11, 5));
        map.Items.Add(At(new Pickup { PickupType = ItemType.ROSARY }, 10, -2));
        map.Items.Add(At(new Pickup { PickupType = ItemType.TREASURE }, 14, -2));
        map.Items.Add(At(new Pickup { PickupType = ItemType.CLOVER }, 15, -2));
        map.Items.Add(At(new Pickup { PickupType = ItemType.MAP_TOKEN }, 16, -2));
        UnityEngine.Object.Registry.Add(map);
        UnityEngine.Object.Registry.Add(At(new TreasureChest(), 12, 8));
        MinimapReader.Reset();
        ok = MinimapReader.Read(points, 10000, out var p1, out var h1);
        Console.WriteLine($"with map manager: {ok}, {points.Count} points (nearest first, gems skipped)");
        foreach (var g in System.Linq.Enumerable.GroupBy(points, pt => pt.Style))
            Console.WriteLine($"  {g.Key}: {System.Linq.Enumerable.Count(g)}, first {System.Linq.Enumerable.First(g).Kind} at {System.Linq.Enumerable.First(g).Position.x}");
        Console.WriteLine($"  draw order: {string.Join(",", System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(points, pt => pt.Style)))}");
        Plugin.MinimapEnemies.Value = "bosses";
        MinimapReader.Read(points, 20000, out _, out _);
        Console.WriteLine($"bosses only: {System.Linq.Enumerable.Count(points, pt => pt.Style == MapPointStyle.Enemy)} enemies, {System.Linq.Enumerable.Count(points, pt => pt.Style == MapPointStyle.Boss)} bosses");
        Plugin.MinimapEnemies.Value = "off";
        MinimapReader.Read(points, 30000, out _, out _);
        Console.WriteLine($"off: {System.Linq.Enumerable.Count(points, pt => pt.Style != MapPointStyle.Item)} enemies/bosses");

        // Items the stage starts with and portals: only in the scene, not in the map's list.
        // One pickup is in both (counted once); gems in the scene are skipped.
        var shared = At(new Pickup { PickupType = ItemType.RELIC }, 40, 5);
        map.Items.Clear();
        map.Items.Add(shared);
        UnityEngine.Object.Registry.Add(shared);
        UnityEngine.Object.Registry.Add(At(new Pickup { PickupType = ItemType.WEAPON, IsStagePickup = true }, 200, 5));
        UnityEngine.Object.Registry.Add(At(new Pickup { PickupType = ItemType.TELEPORTER, IsStagePickup = true, HasMapTokenData = true, MapTokenFrameName = "portal.png", MapTokenTexture = "items" }, -300, 40));
        UnityEngine.Object.Registry.Add(At(new Pickup { PickupType = ItemType.GEM }, 11, 6));
        Plugin.MinimapEnemies.Value = "off";
        MinimapReader.Read(points, 60000, out _, out _);
        MinimapReader.Read(points, 80000, out _, out _); // 15 s later: the sources are logged
        Console.WriteLine("with scene pickups: " + string.Join(",", System.Linq.Enumerable.Select(points, pt => pt.Kind)));

        // Item groups
        Plugin.MinimapEnemies.Value = "off";
        Plugin.MinimapChests = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        Plugin.MinimapRelics = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        Plugin.MinimapMinor = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        Plugin.MinimapCoins = new BepInEx.Configuration.ConfigEntry<bool> { Value = false };
        map.Items.Add(At(new Pickup { PickupType = ItemType.COIN }, 12, 6));
        map.Items.Add(At(new Pickup { PickupType = ItemType.COINBAGMAX }, 13, 6));
        map.Items.Add(At(new Pickup { PickupType = ItemType.STATIC_GOLDPILE }, 14, 6));
        map.Items.Add(At(new Pickup { PickupType = ItemType.GILDED }, 15, 6));
        map.Items.Add(At(new Pickup { PickupType = ItemType.TP_KARMA_COIN }, 16, 6));
        string Kinds() { MinimapReader.Read(points, 40000, out _, out _); return string.Join(",", System.Linq.Enumerable.Select(points, pt => pt.Kind)); }
        Console.WriteLine("all groups: " + Kinds());
        Plugin.MinimapMinor.Value = false;
        Console.WriteLine("no small pickups: " + Kinds());
        Plugin.MinimapChests.Value = false;
        Console.WriteLine("no chests either: " + Kinds());
        Plugin.MinimapRelics.Value = false;
        Console.WriteLine("nothing: '" + Kinds() + "'");
        Plugin.MinimapCoins.Value = true;
        Console.WriteLine("only coins switched on: " + Kinds());
        var modes = new List<string>();
        Plugin.MinimapEnemies.Value = "ALL ";
        for (int k = 0; k < 4; k++) { modes.Add(Plugin.EnemyMode()); Plugin.NextEnemyMode(); }
        Console.WriteLine("Enemies button: " + string.Join(" -> ", modes));
        float size = 0.24f; var sizes = new List<string>();
        for (int k = 0; k < 8; k++) { size = MinimapOverlay.NextSize(size, 1); sizes.Add(size.ToString("0.00")); }
        Console.WriteLine("Size +: " + string.Join(" ", sizes));
        sizes.Clear();
        for (int k = 0; k < 11; k++) { size = MinimapOverlay.NextSize(size, -1); sizes.Add(size.ToString("0.00")); }
        Console.WriteLine("Size -: " + string.Join(" ", sizes));
        float range = 4f; var ranges = new List<float>();
        for (int k = 0; k < 4; k++) { range = MinimapOverlay.NextRange(range, 1); ranges.Add(range); }
        for (int k = 0; k < 7; k++) { range = MinimapOverlay.NextRange(range, -1); ranges.Add(range); }
        Console.WriteLine("Range from 4, +4 then -7: " + string.Join(" ", ranges) + $"; from 5: -{MinimapOverlay.NextRange(5f, -1)} +{MinimapOverlay.NextRange(5f, 1)}");

        // Stage map image: read from the map manager; no pause map image in the fakes, so it warns.
        map._detailedMapSprite = new UnityEngine.Sprite { name = "TestStageMap", rect = new UnityEngine.Rect(0, 0, 512, 256) };
        MinimapReader.UpdateStageMap(50000);
        Console.WriteLine($"stage map status: {StageMap.Status}");

        // Co-op: the other players are friends on the map; dead ones are left out, and so is a
        // second character on your own position. A follower (no weapons or items, e.g. an enemy
        // Siugnas turned into an ally) is no player at all.
        Plugin.MinimapFriends = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        var me = GM.Core.Player;
        GM.Core.AllPlayers = new List<CharacterController> { me, At(new CharacterController(), 90, 5), At(new CharacterController { IsDead = true }, 20, 5), At(new CharacterController(), 12, 9),
            At(new CharacterController(), me.transform.position.x + 0.1f, me.transform.position.y),
            At(new CharacterController { WeaponsManager = null, AccessoriesManager = null }, 30, 7) };
        MinimapReader.Read(points, 90000, out var centre, out _);
        Console.WriteLine($"co-op: centre {centre.x},{centre.y}; friends " + string.Join(", ",
            System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(points, pt => pt.Style == MapPointStyle.Friend), pt => $"{pt.Kind} at {pt.Position.x},{pt.Position.y}")));
        Plugin.MinimapFriends.Value = false;
        MinimapReader.Read(points, 95000, out _, out _);
        Console.WriteLine($"friends off: {System.Linq.Enumerable.Count(points, pt => pt.Style == MapPointStyle.Friend)}");

        // Whose recommendations? Player 1 on one screen, online the character the camera follows.
        // A teammate running through you doesn't take over; once clearly nearer, they do.
        CharacterController first = At(new CharacterController(), 0, 0), second = At(new CharacterController(), 50, 0);
        GM.Core.AllPlayers = new List<CharacterController> { first, second };
        var cam = At(new UnityEngine.Camera(), 50, 0);
        UnityEngine.Camera.main = cam;
        string Own() => "P" + (RunReader.Read().Players.Find(p => p.Own).Index + 1);
        Console.WriteLine($"own character on one screen: {Own()}");
        GM.Core.IsOnlineMultiplayer = true;
        Console.WriteLine($"online, camera at P2: {Own()}");
        At(first, 50.1f, 0); At(second, 50.6f, 0);
        Console.WriteLine($"P1 runs through you: {Own()}");
        UnityEngine.Camera.main = null;
        Console.WriteLine($"no camera for a moment: {Own()}");
        UnityEngine.Camera.main = cam;
        At(second, 60, 0);
        Console.WriteLine($"camera follows P1: {Own()}");
        UnityEngine.Camera.main = null;
        GM.Core.IsOnlineMultiplayer = false;
        RunReader.ResetOwn();
        GM.Core.AllPlayers = null;

        Plugin.OverlayVisible = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        Plugin.MinimapVisible = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        Plugin.MinimapEnabled = new BepInEx.Configuration.ConfigEntry<bool> { Value = true };
        var next = typeof(Plugin).Assembly.GetType("VSCheatsheetBridge.BridgeBehaviour")
            .GetMethod("NextVisibility", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var steps = new List<string>();
        for (int k = 0; k < 5; k++) { steps.Add($"{(Plugin.OverlayVisible.Value ? "O" : "-")}{(Plugin.MinimapVisible.Value ? "M" : "-")}"); next.Invoke(null, null); }
        Console.WriteLine("F8 cycle: " + string.Join(" -> ", steps));
        Plugin.MinimapEnabled.Value = false;
        steps.Clear();
        for (int k = 0; k < 3; k++) { steps.Add(Plugin.OverlayVisible.Value ? "O" : "-"); next.Invoke(null, null); }
        Console.WriteLine("F8 without minimap: " + string.Join(" -> ", steps));
    }
}
