using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace VSCheatsheetBridge;

// Asks the game which weapons and items its level-ups can offer in this run. What isn't unlocked
// yet is missing there (LevelUpFactory.ExcludeNonOwnedLockedWeapons).
//
// One question per weapon, via LevelUpFactory's own yes/no methods: the lists themselves
// (UnlockedWeapons, WeaponStore) are Il2Cpp generics of the enum WeaponType, and such types have
// crashed the game before (see GameSprites.LoadFrames).
internal static class LevelUpPool
{
    /// <summary>Unlocked from the start: if none of them is there, the answers can't be right.</summary>
    private static readonly string[] StartWeapons = { "WHIP", "MAGIC_MISSILE", "KNIFE", "AXE", "HOLYBOOK", "HOLYWATER", "LAUREL" };
    private static readonly string[] StartItems = { "POWER", "ARMOR" };

    private static bool _logged;

    /// <summary>Call when a run ends: the next one logs its result again.</summary>
    public static void Reset() => _logged = false;

    /// <summary>The state per game ID as of now. Every answer is asked only once per call.</summary>
    public static Func<string, PoolState> Query()
    {
        object factory = RunReader.GetMember(RunReader.GameManager(), "LevelUpFactory", "_levelUpFactory");
        Type weaponType = RunReader.FindGameType("WeaponType");
        MethodInfo contains = Method(factory, "DoesWeaponStoreContainWeaponType", weaponType);
        MethodInfo banished = Method(factory, "IsBanished", weaponType);
        if (contains == null)
        {
            if (!_logged) Plugin.Logger.LogWarning("[LevelUpPool] level-up pool not readable, unlock hints stay general");
            _logged = true;
            return _ => PoolState.Unknown;
        }

        var known = new Dictionary<string, PoolState>();
        PoolState Ask(string gameId)
        {
            if (gameId == null) return PoolState.Unknown;
            if (known.TryGetValue(gameId, out PoolState state)) return state;
            state = PoolState.Unknown;
            try
            {
                if (Enum.TryParse(weaponType, gameId, out object type))
                {
                    var args = new[] { type };
                    state = contains.Invoke(factory, args) is true ? PoolState.Available
                        : banished?.Invoke(factory, args) is true ? PoolState.Banished : PoolState.Missing;
                }
            }
            catch (Exception ex) { RunReader.WarnOnce("levelUpPool", ex); }
            return known[gameId] = state;
        }

        // Weapons and items may be kept apart by the game, so check both.
        bool weapons = StartWeapons.Any(x => Ask(x) == PoolState.Available);
        bool items = StartItems.Any(x => Ask(x) == PoolState.Available);
        if (!_logged)
        {
            _logged = true;
            Plugin.Logger.LogInfo($"[LevelUpPool] start weapons {(weapons ? "found" : "not found")}, start items {(items ? "found" : "not found")}; " +
                string.Join(", ", new[] { "TP_DARKRIFT", "TP_ICEBRAND", "TP_VALMANWAY", "SILF", "CROSS", "DURATION" }.Select(x => $"{x} {Ask(x)}")));
        }
        return id =>
        {
            PoolState state = Ask(id);
            return state == PoolState.Missing && !(Plugin.Advisor.IsItem(id) ? items : weapons) ? PoolState.Unknown : state;
        };
    }

    private static MethodInfo Method(object factory, string name, Type weaponType) =>
        factory == null || weaponType == null ? null
            : factory.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, new[] { weaponType }, null);
}
