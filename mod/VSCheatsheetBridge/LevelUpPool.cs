using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace VSCheatsheetBridge;

// Which weapons and items can level-ups offer? Those unlocked in the player's save.
//
// From the save file, not from the running game: its lists (PlayerOptionsData.UnlockedWeapons,
// LevelUpFactory.WeaponStore) are Il2Cpp generics of the enum WeaponType, and such types have
// crashed the game before (see GameSprites.LoadFrames). LevelUpFactory's yes/no method
// DoesWeaponStoreContainWeaponType is no help: it says yes for locked weapons too (Dark Rift,
// checked in the game on 25 December 2026).
//
// The file is only read, never written, and nothing of it leaves the computer.
internal static class LevelUpPool
{
    /// <summary>Unlocked from the start: if none of them is in the save, it was misread.</summary>
    private static readonly string[] FromStart = { "WHIP", "MAGIC_MISSILE", "KNIFE", "POWER", "ARMOR" };

    /// <summary>Look for a newer save at most this often: the overlay asks on every change of the run.</summary>
    private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(10);

    internal sealed class Unlocked
    {
        public readonly HashSet<string> Weapons = new();
        /// <summary>Switched off by the player in the collection: never offered.</summary>
        public readonly HashSet<string> Sealed = new();
    }

    private static Unlocked _save;
    private static string _file;
    private static DateTime _written, _checked;
    private static bool _logged;

    /// <summary>Call when a run ends: the next one reads the save again.</summary>
    public static void Reset() { _checked = default; _logged = false; }

    /// <summary>The state per game ID as of now.</summary>
    public static Func<string, PoolState> Query()
    {
        Unlocked save = Load();
        if (save == null) return _ => PoolState.Unknown;

        object factory = RunReader.GetMember(RunReader.GameManager(), "LevelUpFactory", "_levelUpFactory");
        Type weaponType = RunReader.FindGameType("WeaponType");
        MethodInfo banished = factory == null || weaponType == null ? null
            : factory.GetType().GetMethod("IsBanished", BindingFlags.Public | BindingFlags.Instance, null, new[] { weaponType }, null);
        var known = new Dictionary<string, PoolState>();
        return gameId =>
        {
            if (gameId == null) return PoolState.Unknown;
            if (known.TryGetValue(gameId, out PoolState state)) return state;
            state = StateOf(save, gameId);
            try
            {
                if (state == PoolState.Available && banished != null && Enum.TryParse(weaponType, gameId, out object type)
                    && banished.Invoke(factory, new[] { type }) is true) state = PoolState.Banished;
            }
            catch (Exception ex) { RunReader.WarnOnce("levelUpPool", ex); }
            return known[gameId] = state;
        };
    }

    internal static PoolState StateOf(Unlocked save, string gameId) =>
        save.Sealed.Contains(gameId) ? PoolState.Banished : save.Weapons.Contains(gameId) ? PoolState.Available : PoolState.Missing;

    /// <summary>The unlocked and sealed weapons and items of a save (JSON); null if they aren't in there.</summary>
    internal static Unlocked Parse(string json)
    {
        int start = json.IndexOf('{');
        if (start < 0) return null;
        using JsonDocument doc = JsonDocument.Parse(json.Substring(start));
        var save = new Unlocked();
        Add(save.Weapons, "UnlockedWeapons");
        Add(save.Sealed, "SealedWeapons");
        return FromStart.Any(save.Weapons.Contains) ? save : null;

        void Add(HashSet<string> to, string list)
        {
            if (!doc.RootElement.TryGetProperty(list, out JsonElement items) || items.ValueKind != JsonValueKind.Array) return;
            foreach (JsonElement x in items.EnumerateArray())
                if (x.ValueKind == JsonValueKind.String) to.Add(x.GetString());
        }
    }

    private static Unlocked Load()
    {
        if (DateTime.UtcNow - _checked < CheckEvery) return _save;
        _checked = DateTime.UtcNow;
        try
        {
            FileInfo newest = Saves().OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
            if (newest != null && (newest.FullName != _file || newest.LastWriteTimeUtc != _written))
            {
                // The game may be writing it right now.
                using var stream = new FileStream(newest.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                _save = Parse(reader.ReadToEnd()) ?? _save;
                _file = newest.FullName;
                _written = newest.LastWriteTimeUtc;
            }
        }
        // Half-written or locked: keep the last answer, the next check tries again.
        catch (Exception ex) { RunReader.WarnOnce("levelUpPool", ex); }
        if (!_logged)
        {
            _logged = true;
            Plugin.Logger.LogInfo(_save == null ? "[LevelUpPool] no readable save found, unlock hints stay general"
                : $"[LevelUpPool] {_save.Weapons.Count} weapons and items unlocked, {_save.Sealed.Count} sealed, save from {_written.ToLocalTime():yyyy-MM-dd HH:mm}; " +
                  string.Join(", ", new[] { "TP_DARKRIFT", "TP_ICEBRAND", "EX_CANNON1" }.Select(x => $"{x} {StateOf(_save, x)}")));
        }
        return _save;
    }

    // The game's own backup, one folder per Steam account: AppData/LocalLow, also inside Proton. The
    // newest one belongs to the account that is playing.
    private static IEnumerable<FileInfo> Saves()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "AppData", "LocalLow", "poncle", "Vampire Survivors", "SaveBackups");
        return Directory.Exists(folder)
            ? new DirectoryInfo(folder).EnumerateFiles("SaveData*.sav", SearchOption.AllDirectories)
            : Enumerable.Empty<FileInfo>();
    }
}
