using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace VSCheatsheetBridge;

// Data from the cheatsheet app (scripts/export-mod-data.mjs): game ID -> app ID,
// names, max levels, evolutions and the recommendations per character.
internal sealed class CheatsheetData
{
    public Dictionary<string, string> Characters { get; set; } = new();
    public Dictionary<string, string> Weapons { get; set; } = new();
    public Dictionary<string, string> Passives { get; set; } = new();
    public Dictionary<string, NameEntry> Names { get; set; } = new();
    public List<EvolutionEntry> Evolutions { get; set; } = new();
    /// <summary>Character -> weapon or item -> priority (1 = core, 2 = good, 3 = optional).</summary>
    public Dictionary<string, Dictionary<string, int>> Recommendations { get; set; } = new();
    /// <summary>Character -> weapon or item -> reason (de/en): clear advice from the wiki against it.</summary>
    public Dictionary<string, Dictionary<string, Dictionary<string, string>>> Avoid { get; set; } = new();
    /// <summary>Weapon or item -> general strength from community tier lists (1 = strong, 2 = good, 3 = decent).</summary>
    public Dictionary<string, int> Community { get; set; } = new();
    /// <summary>Weapon -> stats from the wiki that directly affect it (might, area, amount, ...).</summary>
    public Dictionary<string, List<string>> Scales { get; set; } = new();
    /// <summary>Passive item -> stats it raises (Spinach -> might, Candelabrador -> area, ...).</summary>
    public Dictionary<string, List<string>> ItemStats { get; set; } = new();
    /// <summary>Passive items that don't take one of the 6 slots (e.g. gifts from DLCs).</summary>
    public List<string> NoSlot { get; set; } = new();
    /// <summary>Character -> what its bonus does to stats and weapons (src/data/character-profiles.json).</summary>
    public Dictionary<string, CharacterProfile> Profiles { get; set; } = new();
    /// <summary>Weapon or item -> how to unlock it, in German and English (src/data/unlocks.json).</summary>
    public Dictionary<string, Dictionary<string, string>> Unlocks { get; set; } = new();
    /// <summary>Items that never come up in level-ups but lie in the stage (rings and Metaglios).</summary>
    public List<string> StageFinds { get; set; } = new();

    public static CheatsheetData Load(string path)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<CheatsheetData>(File.ReadAllText(path), options) ?? new CheatsheetData();
    }
}

internal sealed class NameEntry
{
    public string De { get; set; }
    public string En { get; set; }
    public int Max { get; set; }
    /// <summary>Game ID, used for the image.</summary>
    public string G { get; set; }
}

internal sealed class EvolutionEntry
{
    public string Kind { get; set; }
    public string Result { get; set; }
    public List<Ingredient> Weapons { get; set; } = new();
    public List<Ingredient> Passives { get; set; } = new();
    public List<string> Characters { get; set; }
    /// <summary>What it needs besides weapons and items (a relic, a level), in German and English; may be null.</summary>
    public Dictionary<string, string> Conditions { get; set; }
}

internal sealed class Ingredient
{
    public string Id { get; set; }
    public bool Max { get; set; }
}

/// <summary>What a character's bonus does, read by hand from its bonus text (src/data/types.ts).</summary>
internal sealed class CharacterProfile
{
    /// <summary>Stats the bonus raises for the whole run, e.g. Gennaro: amount.</summary>
    public List<string> Boosts { get; set; } = new();
    /// <summary>Stats the character's ability depends on, e.g. Space Dude: cooldown; overheal: recovery.</summary>
    public List<string> Uses { get; set; } = new();
    /// <summary>Stats the character starts with a penalty in, e.g. Poe: max health.</summary>
    public List<string> Lacks { get; set; } = new();
    /// <summary>Stats that do nothing for the character, e.g. armor for one who can't be damaged.</summary>
    public List<string> Ignores { get; set; } = new();
    /// <summary>Weapons the bonus names: adept with them, or the ability triggers them.</summary>
    public List<string> Weapons { get; set; } = new();
}

// ---- What the overlay shows -------------------------------------------------------------

internal enum RowStatus { Missing, NeedsMax, Ready, Evolved, NoEvolution }

/// <summary>An image in the overlay: weapon or item with its level.</summary>
internal sealed class Icon
{
    public string Id;
    public string GameId;
    public string Name;
    public int Level;
    public int Max;
    /// <summary>Owned in the run (otherwise faded).</summary>
    public bool Owned = true;
    /// <summary>Comes from another player (co-op), e.g. "P2".</summary>
    public string From;
    /// <summary>Still needs max level for the evolution.</summary>
    public bool NeedsMax;
}

internal sealed class WeaponRow
{
    public Icon Weapon;
    public RowStatus Status;
    /// <summary>Other ingredients of the next evolution (excluding the weapon itself).</summary>
    public List<Icon> Parts = new();
    public Icon Result;
    /// <summary>The recipe of the next evolution; null if there is none.</summary>
    public EvolutionEntry Evolution;
    public string StatusText;
    /// <summary>What the next evolution still needs, in words; null if there is none.</summary>
    public string Need;
    /// <summary>Further steps after the next evolution, e.g. a union with the evolved weapon.</summary>
    public List<EvolutionStep> Next = new();
}

/// <summary>A later evolution step: the other ingredients and the result.</summary>
internal sealed class EvolutionStep
{
    public List<Icon> Parts = new();
    public Icon Result;
    public EvolutionEntry Evolution;
    /// <summary>What it needs, in words, e.g. "2. Tri-Bracelet = Bi-Bracelet to max".</summary>
    public string Need;
}

/// <summary>A choice on the level-up screen with its grade.</summary>
internal sealed class OfferRow
{
    public Icon Item;
    /// <summary>"A+" (strong and brings an evolution closer), "A" (best fit) to "D" (no fit known);
    /// "?" if the item is not in the app's data.</summary>
    public string Grade;
    /// <summary>Why, e.g. "for Bloody Tear"; null for D.</summary>
    public string Reason;
    /// <summary>Points behind the grade; the overlay lists the best first.</summary>
    public double Score;
    /// <summary>Brings an evolution closer: listed before all choices that don't.</summary>
    public bool Evolves;
    /// <summary>The character's recommendation: priority 1 (core) to 3 (optional), 0 if none.</summary>
    public int Recommended;
}

internal sealed class PlayerPanel
{
    public string Title;
    public List<WeaponRow> Rows = new();
    public List<Icon> Passives = new();
    /// <summary>Choices on the open level-up screen, best first (empty: no level-up).</summary>
    public List<OfferRow> Offers = new();
    /// <summary>What to go for next, best first (at most MaxSteps).</summary>
    public List<NextStep> Steps = new();
    /// <summary>Weapons and items you still need that level-ups don't offer, and how to get them.</summary>
    public List<NextStep> Unlocks = new();
    public string UnlocksTitle;
}

/// <summary>Can a weapon or item come up in this run's level-ups?</summary>
internal enum PoolState
{
    /// <summary>The game's answer could not be read.</summary>
    Unknown,
    Available,
    /// <summary>Not in the level-up pool: usually not unlocked yet.</summary>
    Missing,
    Banished,
}

/// <summary>One line of the overlay's "Next up" list.</summary>
internal sealed class NextStep
{
    public Icon Item;
    /// <summary>What to do, e.g. "Dark Rift" (take it) or "Whip to max".</summary>
    public string Text;
    /// <summary>The main reason, e.g. "for Bloody Tear"; may be null.</summary>
    public string Reason;
}

// What does each weapon still need for its next evolution? Same rules as the app
// (src/logic/evolution.ts), but with the real levels from the game.
//
// Co-op: other players' passive items count toward your own evolutions
// (e.g. another player's Spinach for the Fire Wand) when `sharePassives` is on.
internal sealed class EvolutionAdvisor
{
    private readonly CheatsheetData _data;
    /// <summary>Setting "Language": "auto" (like the game), "de" or "en".</summary>
    private readonly string _setting;
    /// <summary>App IDs of weapons and passive items (their names can come from the game).</summary>
    private readonly HashSet<string> _itemIds;
    private readonly Dictionary<string, string> _names = new();
    private bool _german;
    private bool _gameNames;
    private bool _languageKnown;

    public EvolutionAdvisor(CheatsheetData data, string language)
    {
        _data = data;
        _setting = (language ?? "auto").Trim().ToLowerInvariant();
        _itemIds = new HashSet<string>(data.Weapons.Values.Concat(data.Passives.Values));
    }

    /// <summary>
    /// Overlay language from the setting and the game's language. Names come from the game when
    /// it runs in the overlay language, so they match what the game shows; otherwise from the
    /// app's data in the overlay language. That way labels and names are always in one language.
    /// </summary>
    private void UpdateLanguage()
    {
        string game = GameText.LanguageCode();
        string lang = _setting switch
        {
            "de" => "de",
            "en" => "en",
            _ => (game ?? SystemLanguage()).StartsWith("de") ? "de" : "en",
        };
        bool german = lang == "de";
        bool gameNames = game != null && game.StartsWith(lang);
        if (_languageKnown && german == _german && gameNames == _gameNames) return;
        _languageKnown = true;
        _german = german;
        _gameNames = gameNames;
        _names.Clear();
        Plugin.Logger.LogInfo($"[Language] setting {_setting}, game {game ?? "unknown"} -> overlay {lang}, names from {(gameNames ? "the game" : "the app's data")}");
    }

    // Only used when the game's language cannot be read.
    private static string SystemLanguage()
    {
        try { return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant(); }
        catch { return "en"; }
    }

    private string Name(string id)
    {
        if (_names.TryGetValue(id, out string cached)) return cached;
        string name = id;
        if (_data.Names.TryGetValue(id, out NameEntry n))
        {
            name = (_german ? n.De : n.En) ?? n.En ?? id;
            if (_gameNames && n.G != null && _itemIds.Contains(id)) name = GameText.WeaponName(n.G) ?? name;
        }
        _names[id] = name;
        return name;
    }

    private int MaxLevel(string id) => _data.Names.TryGetValue(id, out NameEntry n) ? n.Max : 0;

    private string GameId(string id) => _data.Names.TryGetValue(id, out NameEntry n) ? n.G : null;

    private string T(string de, string en) => _german ? de : en;

    /// <summary>Is this game ID a passive item (not a weapon)?</summary>
    public bool IsItem(string gameId) => _data.Passives.ContainsKey(gameId);

    /// <summary>Text in the overlay language.</summary>
    public string Text(string de, string en) => T(de, en);

    private sealed class PlayerItems
    {
        public int Index;
        public string Character;
        public readonly List<string> Weapons = new();
        public readonly List<string> Passives = new();
        public readonly Dictionary<string, int> Levels = new();
        /// <summary>Game IDs offered on the level-up screen.</summary>
        public readonly List<string> Offers = new();
    }

    private PlayerItems Map(PlayerSnapshot player)
    {
        var p = new PlayerItems
        {
            Index = player.Index,
            Character = player.Character != null && _data.Characters.TryGetValue(player.Character, out string c) ? c : null,
        };
        foreach (ItemSnapshot w in player.Weapons)
            if (_data.Weapons.TryGetValue(w.Type, out string id) && !p.Levels.ContainsKey("w:" + id)) { p.Weapons.Add(id); p.Levels["w:" + id] = w.Level; }
        foreach (ItemSnapshot it in player.Passives)
            if (_data.Passives.TryGetValue(it.Type, out string id) && !p.Levels.ContainsKey("p:" + id)) { p.Passives.Add(id); p.Levels["p:" + id] = it.Level; }
        p.Offers.AddRange(player.Offers);
        return p;
    }

    private Icon MakeIcon(string id, int level) =>
        new() { Id = id, GameId = GameId(id), Name = Name(id), Level = level, Max = MaxLevel(id) };

    /// <summary>At most this many steps after the next evolution (Bracelet -> Bi-Bracelet -> Tri-Bracelet -> union).</summary>
    private const int MaxFollowUps = 2;

    /// <param name="inGame">Does the game have this game ID (DLC installed)? null: unknown, show everything.</param>
    /// <param name="pool">Can level-ups offer this game ID? null: not known yet.</param>
    /// <param name="onlyOwn">Co-op: only your own character's panel, not your teammates'.</param>
    public List<PlayerPanel> Build(RunSnapshot snap, bool sharePassives, Func<string, bool> inGame = null, bool onlyOwn = false,
        Func<string, PoolState> pool = null)
    {
        UpdateLanguage();
        _pool = pool;
        List<PlayerItems> players = snap.Players.Select(Map).ToList();
        bool coop = players.Count > 1;
        // The teammates' items still count toward your evolutions (sharePassives).
        int own = onlyOwn ? Math.Max(0, snap.Players.FindIndex(p => p.Own)) : -1;
        return players.Where((_, i) => own < 0 || i == own).Select(p => BuildPlayer(p, coop && sharePassives ? players : null, coop, inGame)).ToList();
    }

    private PlayerPanel BuildPlayer(PlayerItems me, List<PlayerItems> team, bool coop, Func<string, bool> inGame)
    {
        var panel = new PlayerPanel();
        if (coop)
            panel.Title = $"P{me.Index + 1}" + (me.Character != null ? " " + Name(me.Character) : "");

        foreach (string weapon in me.Weapons)
        {
            var row = new WeaponRow { Weapon = MakeIcon(weapon, me.Levels["w:" + weapon]) };
            panel.Rows.Add(row);

            // Not with content from DLCs that aren't installed: Thousand Edge has no Million Cut
            // without Valmanway (Ode to Castlevania).
            var candidates = _data.Evolutions
                .Where(e => e.Weapons.Any(w => w.Id == weapon))
                .Where(e => e.Characters == null || (me.Character != null && e.Characters.Contains(me.Character)))
                .Where(e => !me.Weapons.Contains(e.Result) && InGame(e, inGame))
                .Select(e => Check(e, weapon, me, team))
                .OrderBy(r => r.Missing * 10 + r.NotMax)
                .ToList();

            if (candidates.Count == 0)
            {
                bool evolved = _data.Evolutions.Any(e => e.Result == weapon);
                row.Status = evolved ? RowStatus.Evolved : RowStatus.NoEvolution;
                row.StatusText = evolved ? T("entwickelt", "evolved") : T("keine Entwicklung", "no evolution");
                continue;
            }

            CheckResult best = candidates[0];
            row.Parts = best.Parts;
            row.Evolution = best.Evolution;
            row.Result = MakeIcon(best.Evolution.Result, 0);
            row.Weapon.NeedsMax = best.WeaponNeedsMax;
            row.Next = FollowUps(weapon, best.Evolution.Result, me, team, inGame);
            row.Need = Need(1, best, weapon, me, inGame);
            if (best.Missing > 0)
            {
                row.Status = RowStatus.Missing;
                row.StatusText = T("fehlt: ", "missing: ") + string.Join(", ", best.Parts.Where(p => !p.Owned).Select(p => p.Name));
            }
            else if (best.NotMax > 0)
            {
                row.Status = RowStatus.NeedsMax;
                var names = best.Parts.Where(p => p.NeedsMax).Select(p => p.Name).ToList();
                if (best.WeaponNeedsMax) names.Insert(0, row.Weapon.Name);
                row.StatusText = T("noch auf Max: ", "still to max: ") + string.Join(", ", names);
            }
            else
            {
                row.Status = RowStatus.Ready;
                row.StatusText = best.Evolution.Kind == "morph" ? T("BEREIT", "READY") : T("BEREIT - nächste Truhe", "READY - next chest");
            }
        }

        panel.Passives = me.Passives.Select(p => MakeIcon(p, me.Levels["p:" + p])).ToList();
        panel.Offers = GradeOffers(me, team, inGame, panel.Rows, me.Offers);
        panel.Steps = NextSteps(me, team, inGame, panel.Rows);
        AddUnlocks(panel, me, team, inGame);
        return panel;
    }

    // One step of a weapon's way in words: "1. Bloody Tear = Whip to max (3/8) + get Hollow Heart".
    // Names what is still open; what you have already is left out.
    private string Need(int step, CheckResult r, string from, PlayerItems me, Func<string, bool> inGame)
    {
        var open = new List<string>();
        // The weapon itself; in a later step it is the result of the step before.
        bool fromMax = r.Evolution.Weapons.Any(w => w.Id == from && w.Max);
        if (r.WeaponNeedsMax) open.Add(ToMax(Name(from), me.Levels["w:" + from], MaxLevel(from)));
        else if (step > 1) open.Add(fromMax && MaxLevel(from) > 1 ? Name(from) + T(" auf Max", " to max") : Name(from));
        foreach (Icon part in r.Parts)
        {
            if (part.Owned)
            {
                if (part.NeedsMax) open.Add(ToMax(part.Name + (part.From != null ? $" ({part.From})" : ""), part.Level, part.Max));
                continue;
            }
            bool max = part.Max > 1 && r.Evolution.Weapons.Concat(r.Evolution.Passives).Any(x => x.Id == part.Id && x.Max);
            // An evolved weapon has to be made first: say from what.
            EvolutionEntry origin = _data.Weapons.ContainsValue(part.Id)
                ? _data.Evolutions.FirstOrDefault(e => e.Result == part.Id && InGame(e, inGame)
                    && (e.Characters == null || (me.Character != null && e.Characters.Contains(me.Character)))) : null;
            string text = origin != null
                ? $"{part.Name} ({T("aus ", "from ")}{string.Join(" + ", origin.Weapons.Concat(origin.Passives).Select(x => Name(x.Id)))})"
                : _data.StageFinds.Contains(part.Id) ? T($"{part.Name} in der Stage holen", $"get {part.Name} in the stage")
                : T($"{part.Name} holen", $"get {part.Name}");
            if (max) text += T(" und auf Max bringen", " and max it");
            if (origin == null && _pool != null && !_data.StageFinds.Contains(part.Id) && StateOf(part.Id) == PoolState.Missing)
                text += T(" (noch gesperrt)", " (still locked)");
            open.Add(text);
        }
        if (r.Evolution.Conditions != null && r.Evolution.Conditions.TryGetValue(_german ? "de" : "en", out string conditions)) open.Add(conditions);
        string what = open.Count > 0 ? string.Join(" + ", open)
            : r.Evolution.Kind == "morph" ? T("bereit", "ready") : T("bereit, nächste Truhe öffnen", "ready, open the next chest");
        return $"{step}. {Name(r.Evolution.Result)} = {what}";
    }

    private string ToMax(string name, int level, int max) => name + T(" auf Max", " to max") + $" ({level}/{max})";

    // ---- What level-ups can't offer -------------------------------------------------------

    private Func<string, PoolState> _pool;

    /// <summary>The overlay explains at most this many weapons and items (same way: one line).</summary>
    private const int MaxUnlocks = 3;

    // The state of a weapon or item you don't have. Only for those the wiki names a condition for:
    // evolved weapons, stage finds and gifts are never in the level-up pool.
    private PoolState StateOf(string id) =>
        // Stage finds: never in level-ups, but you can still get them in this run.
        _data.StageFinds.Contains(id) ? PoolState.Available : _pool == null || GameId(id) is not string gameId || !_data.Unlocks.ContainsKey(id) ? PoolState.Available : _pool(gameId);

    // Can you still get it in this run through level-ups? If unknown: yes.
    private bool Obtainable(string id, PlayerItems me) =>
        me.Weapons.Contains(id) || me.Passives.Contains(id) || me.Offers.Contains(GameId(id))
        || StateOf(id) is PoolState.Available or PoolState.Unknown;

    // Can you still get everything this evolution needs, over all steps?
    private bool Obtainable(EvolutionEntry e, PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame) =>
        _pool == null || (e.Weapons.SelectMany(w => Ingredients(w.Id, me, team, inGame)).All(x => Obtainable(x, me))
            && e.Passives.All(p => Obtainable(p.Id, me) || (team != null && team.Any(t => t.Passives.Contains(p.Id)))));

    // How to get what your weapons' evolutions (as shown: the next one and "then: ...") and the
    // character's recommendations need, but level-ups don't offer. The same way is one line.
    private void AddUnlocks(PlayerPanel panel, PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame)
    {
        if (_pool == null) return;
        IEnumerable<string> Missing(IEnumerable<Icon> parts) => parts.Where(p => !p.Owned)
            .SelectMany(p => _data.Weapons.ContainsValue(p.Id) ? Ingredients(p.Id, me, team, inGame) : new[] { p.Id });
        IEnumerable<string> wanted = panel.Rows.SelectMany(r => Missing(r.Parts))
            .Concat(panel.Rows.SelectMany(r => r.Next).SelectMany(s => Missing(s.Parts)));
        if (me.Character != null && _data.Recommendations.TryGetValue(me.Character, out Dictionary<string, int> recs))
            wanted = wanted.Concat(recs.Where(r => r.Value <= 2).OrderBy(r => r.Value)
                .SelectMany(r => _data.Weapons.ContainsValue(r.Key) ? Ingredients(r.Key, me, team, inGame) : new[] { r.Key }));
        List<string> open = wanted.Distinct()
            .Where(x => !me.Weapons.Contains(x) && !me.Passives.Contains(x) && _data.Unlocks.ContainsKey(x)
                && (inGame == null || GameId(x) == null || inGame(GameId(x)))).ToList();
        List<string> missing = open.Where(x => _data.StageFinds.Contains(x) || StateOf(x) == PoolState.Missing).ToList();
        panel.UnlocksTitle = T("Nicht beim Level-up, so bekommst du sie:", "Not in level-ups, how to get them:");
        if (missing.Count == 0)
        {
            // The game didn't tell: say how, without claiming that they are locked.
            missing = open.Where(x => StateOf(x) == PoolState.Unknown).ToList();
            panel.UnlocksTitle = T("Falls noch gesperrt:", "If still locked:");
        }
        panel.Unlocks = missing.GroupBy(How).Take(MaxUnlocks)
            .Select(g => new NextStep { Item = MakeIcon(g.First(), 0), Text = string.Join(", ", g.Select(Name)), Reason = g.Key }).ToList();
    }

    private string How(string id) =>
        _data.Unlocks.TryGetValue(id, out var how) && how.TryGetValue(_german ? "de" : "en", out string text) ? text : "";

    // ---- Next steps -----------------------------------------------------------------------

    /// <summary>The overlay lists at most this many next steps.</summary>
    private const int MaxSteps = 3;

    // What to go for next: first the chest for evolutions that are ready, then the choices that
    // would get the best level-up grade if the game offered them now. The same grades as on the
    // level-up screen, so the two never contradict each other. Works for every character: without
    // recommendations, evolutions and the stats your weapons use decide.
    private List<NextStep> NextSteps(PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame, List<WeaponRow> weaponRows)
    {
        var steps = new List<NextStep>();
        foreach (WeaponRow row in weaponRows)
            if (row.Status == RowStatus.Ready && row.Result != null && steps.All(s => s.Item.Id != row.Result.Id))
                steps.Add(new NextStep { Item = row.Result, Text = row.Result.Name, Reason = row.StatusText });
        foreach (OfferRow row in GradeOffers(me, team, inGame, weaponRows, null))
        {
            if (row.Score < ForC) continue;
            bool owned = me.Weapons.Contains(row.Item.Id) || me.Passives.Contains(row.Item.Id);
            steps.Add(new NextStep
            {
                Item = row.Item,
                Text = owned ? row.Item.Name + T(" auf Max", " to max") : row.Item.Name,
                // "Dark Rift to max · for ...", not "to max · max for ..."
                // And where a new one comes from, if the game says level-ups can offer it.
                Reason = string.Join(" · ", new[]
                {
                    row.Reason?.Split(" · ")[0].Replace(T("Max für ", "max for "), T("für ", "for ")),
                    !owned && _pool != null && _pool(row.Item.GameId) == PoolState.Available ? T("beim Level-up", "from level-ups") : null,
                }.Where(x => x != null)),
            });
        }
        return steps.Take(MaxSteps).ToList();
    }

    // Game IDs worth suggesting: what you have below max level, what your evolutions and the build
    // plan still need, and the item for each stat. Only what a level-up can bring: no evolved
    // weapons (their ingredients instead), nothing without a free slot, no items outside the slots
    // (gifts, stage finds), nothing the game doesn't have or level-ups can't offer (still locked),
    // nothing the wiki advises against.
    private List<string> Candidates(PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame, BuildPlan plan,
        IEnumerable<string> ingredients, int freeWeapons, int freePassives)
    {
        Dictionary<string, Dictionary<string, string>> avoided =
            me.Character != null && _data.Avoid.TryGetValue(me.Character, out var a) ? a : null;
        IEnumerable<string> ids = me.Weapons.Where(x => me.Levels["w:" + x] < MaxLevel(x))
            .Concat(me.Passives.Where(x => me.Levels["p:" + x] < MaxLevel(x)))
            .Concat(ingredients)
            .Concat(plan.Weapons.SelectMany(x => Ingredients(x, me, team, inGame)))
            .Concat(plan.Passives)
            .Concat(_data.ItemStats.Keys)
            .Distinct();
        var offers = new List<string>();
        foreach (string id in ids)
        {
            string gameId = GameId(id);
            if (gameId == null || !Obtainable(id, me) || (inGame != null && !inGame(gameId)) || (avoided != null && avoided.ContainsKey(id))) continue;
            bool isWeapon = _data.Weapons.ContainsKey(gameId);
            if (!isWeapon && !_data.Passives.ContainsKey(gameId)) continue;
            bool owned = isWeapon ? me.Weapons.Contains(id) : me.Passives.Contains(id);
            if (owned ? me.Levels[(isWeapon ? "w:" : "p:") + id] >= MaxLevel(id)
                : isWeapon ? freeWeapons == 0 || _data.Evolutions.Any(e => e.Result == id)
                : freePassives == 0 || _data.NoSlot.Contains(id)) continue;
            offers.Add(gameId);
        }
        return offers;
    }

    // ---- Level-up grades ------------------------------------------------------------------

    // Grades the choices on the level-up screen. Order of importance:
    //   1. Evolution first: a choice that brings an evolution closer (a missing ingredient, a
    //      level the evolution needs while all ingredients are there, or a new weapon whose
    //      evolution items you already have) always ranks above choices that don't, and gets
    //      at least an A; A+ if it also fits your current build or is recommended for the
    //      character.
    //   2. Within each group, points from these checks (per check only its best finding):
    //      Evolution  missing ingredient 3; needs max level 3 if all ingredients are there,
    //                 otherwise 2. Only evolutions that still fit into your slots: a union needs
    //                 a slot for each of its weapons at once (Spellstrom three), an evolved weapon
    //                 it needs takes the slot of its base weapon.
    //                 A step later (not "evolution first"): an ingredient for the evolution after
    //                 the next one (Valmanway for Million Cut while you have the Knife), or for an
    //                 evolved weapon your next evolution needs (Whip and Hollow Heart for Bloody
    //                 Tear, which Fuwalafuwaloo needs next to Vento Sacro): 2; a level such an
    //                 evolution needs for an item you have: 1.
    //      Pairing    a new weapon that evolves with items you have: 2; with items your build
    //                 still wants: 1.
    //      Character  the app's recommendation, core/good/optional (priority 1/2/3): 4/3/2. A
    //                 recommended evolved weapon counts for the weapons it comes from.
    //      Bonus      the character's own bonus (src/data/character-profiles.json): a weapon that
    //                 scales with a stat the bonus raises: 1 per stat, at most 2 (not Might and
    //                 Cooldown, which help every weapon); one that scales with a stat the
    //                 character lacks: -1. A weapon the bonus names (adept, or the ability
    //                 triggers it): 3. An item that feeds the ability: 2; one that makes up for a
    //                 weakness: 1; one that does nothing for the character: -2 (unless an
    //                 evolution or the build plan wants it).
    //      Build      a weapon is affected by stats your items raise: 1 per item you have, 0.5
    //                 per item the build still wants, half that for Might and Cooldown, which
    //                 affect almost every weapon. An item raises a stat that affects your
    //                 weapons: 1 per weapon you have, 0.5 per recommended weapon. At most 3.
    //      Community  tier lists, tier 1/2/3: 2/1.5/1. A weapon also counts with the tier of
    //                 what it evolves into, unless the evolution already counted above.
    //      Slots      a new weapon or item that would leave no room for the weapons or items your
    //                 weapons still need for their next evolution: -2. A new weapon whose
    //                 evolution item would find no room: -1. A new weapon whose unions would find
    //                 no room for their other weapons: -1. A new weapon or item that takes the
    //                 last slot of its kind without being worth it (no evolution, no core or good
    //                 recommendation, a weapon that pairs with nothing and evolves into nothing
    //                 later, an item the build doesn't want): -1. Upgrading something you have
    //                 when that kind has two slots left: +0.5, at most one: +1. Only the first of
    //                 these that applies counts.
    //   Sum: from 3 = A, from 2 = B, from 1 = C, below = D.
    //   3. Clear advice from the wiki against a choice for the character: D and last.
    // The reason shows the two checks with the most points, plus a slot warning if there is one.
    private const double ForA = 3, ForB = 2, ForC = 1;
    /// <summary>Weapon and passive item slots.</summary>
    private const int Slots = 6;

    private const double Owned = 1, Planned = 0.5, MaxBuild = 3;
    /// <summary>Character bonus: at most 2 for a weapon's stats, 3 for a weapon the bonus names.</summary>
    private const double MaxBonus = 2, AbilityWeapon = 3;
    /// <summary>An ingredient for an evolution that needs another evolution first; a level for one.</summary>
    private const double LaterPoints = 2, LaterMax = 1;
    // Ingredients for the third evolution of a chain: they matter, but only after the second.
    private const double ThirdPoints = 1.5;
    // A new weapon: each evolution after its first that still fits into your slots, more if you
    // have its other ingredients already; at most MaxPotential.
    private const double Potential = 0.5, PotentialOwned = 1, MaxPotential = 1;

    /// <param name="offers">Game IDs to grade; null: everything worth suggesting (Candidates).</param>
    private List<OfferRow> GradeOffers(PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame, List<WeaponRow> weaponRows,
        List<string> offers)
    {
        if (offers != null && offers.Count == 0) return new List<OfferRow>();
        var rows = new List<OfferRow>();
        CharacterProfile profile = Profile(me.Character);

        bool Applies(EvolutionEntry e) =>
            (e.Characters == null || (me.Character != null && e.Characters.Contains(me.Character))) && InGame(e, inGame)
            && Obtainable(e, me, team, inGame);

        // Free slots. An evolution counts only while its missing parts still fit: a union needs a
        // slot for each of its weapons at once (Spellstrom three); an evolved weapon it needs grows
        // in the slot of its base weapon (see SlotWeapons).
        int freeWeapons = Math.Max(0, Slots - me.Weapons.Count);
        int freePassives = Math.Max(0, Slots - me.Passives.Count(x => !_data.NoSlot.Contains(x)));
        bool Fits(IEnumerable<Icon> parts)
        {
            List<Icon> all = parts.ToList();
            return SlotWeaponsOf(all, me, inGame).Count <= freeWeapons && SlotItemsOf(all, me, team, inGame).Count <= freePassives;
        }

        // The items your weapons still need for their next evolution (the one the overlay shows),
        // if it still fits: they need passive slots. No slots for what you can't get in this run.
        List<WeaponRow> next = weaponRows
            .Where(r => Fits(r.Parts) && (r.Evolution == null || Obtainable(r.Evolution, me, team, inGame))).ToList();
        List<string> needed = SlotItemsOf(next.SelectMany(r => r.Parts), me, team, inGame);
        // The same for weapons: partners your weapons still need for their next evolution (unions
        // such as Peachone + Ebony Wings); they need weapon slots. A partner that is an evolved
        // weapon itself counts as its base weapon (see SlotWeapons).
        List<string> neededWeapons = SlotWeaponsOf(next.SelectMany(r => r.Parts), me, inGame);
        // Weapons for later evolutions can also use the slots your unions free until then.
        int laterFreeWeapons = freeWeapons + SlotsFreedByUnions(next, me);
        // And for the second and third evolution of each weapon, as far as they fit next to that.
        var (laterItems, laterWeapons) = LaterSlots(next, needed, neededWeapons, me, team, inGame, laterFreeWeapons, freePassives);
        // Ingredients a step later: for the evolution after next, or for an evolved weapon the next
        // one needs. Their items also join the build plan.
        Dictionary<string, (double points, string reason)> later = LaterNeeds(me, team, inGame, Applies, freeWeapons, laterFreeWeapons, freePassives);
        BuildPlan plan = Plan(me, inGame, later.Keys);
        offers ??= Candidates(me, team, inGame, plan, needed.Concat(neededWeapons).Concat(laterItems).Concat(laterWeapons).Concat(later.Keys), freeWeapons, freePassives);
        foreach (string gameId in offers)
        {
            string id = _data.Weapons.TryGetValue(gameId, out string w) ? w
                : _data.Passives.TryGetValue(gameId, out string p) ? p : null;
            if (id == null)
            {
                // Newer than the app's data: name from the game, no grade.
                rows.Add(new OfferRow { Item = new Icon { GameId = gameId, Name = GameText.WeaponName(gameId) ?? gameId }, Grade = "?", Score = 0 });
                continue;
            }

            // Check -> best points and reason, in the order of the checks.
            var found = new List<(string check, double points, string reason, bool owned)>();
            void Add(string check, double points, string reason, bool owned = false)
            {
                int i = found.FindIndex(f => f.check == check);
                if (i < 0) found.Add((check, points, reason, owned));
                else if (points > found[i].points) found[i] = (check, points, reason, owned);
            }

            // Evolutions of the weapons you have: is the choice a missing ingredient, or does
            // it still need max level?
            foreach (string weapon in me.Weapons)
            {
                foreach (EvolutionEntry e in _data.Evolutions)
                {
                    if (!e.Weapons.Any(x => x.Id == weapon) || me.Weapons.Contains(e.Result) || !Applies(e)) continue;
                    CheckResult r = Check(e, weapon, me, team);
                    if (!Fits(r.Parts)) continue;
                    Icon part = r.Parts.FirstOrDefault(x => x.Id == id);
                    if (part != null && !part.Owned) Add("evolution", 3, T("für ", "for ") + Name(e.Result));
                    bool needsMax = (id == weapon && r.WeaponNeedsMax) || (part != null && part.Owned && part.NeedsMax && part.From == null);
                    if (needsMax) Add("evolution", r.Missing == 0 ? 3 : 2, T("Max für ", "max for ") + Name(e.Result));
                }
            }
            if (later.TryGetValue(id, out var step)) Add("evolution", step.points, step.reason);

            // A new weapon that evolves with items you already have. Also: which items would its
            // easiest evolution still need (for the slot check)?
            bool isWeapon = _data.Weapons.ContainsKey(gameId);
            bool isNew = isWeapon ? !me.Weapons.Contains(id) : !me.Passives.Contains(id);
            List<string> weaponNeeds = null;
            if (isWeapon && isNew)
            {
                foreach (EvolutionEntry e in _data.Evolutions)
                {
                    // Not into something you already have (the Axe while you have Death Spiral).
                    if (e.Passives.Count == 0 || !e.Weapons.Any(x => x.Id == id) || me.Weapons.Contains(e.Result) || !Applies(e)) continue;
                    bool Have(string p) => me.Passives.Contains(p) || (team != null && team.Any(t => t.Passives.Contains(p)));
                    string names = string.Join(", ", e.Passives.Select(x => Name(x.Id)));
                    if (e.Passives.All(x => Have(x.Id))) Add("pairing", 2, T("passt zu ", "pairs with ") + names);
                    else if (e.Passives.All(x => Have(x.Id) || plan.Passives.Contains(x.Id)))
                        Add("pairing", 1, T("passt zum Build: ", "fits the build: ") + names);
                    List<string> missing = e.Passives.Select(x => x.Id)
                        .Where(x => !Have(x) && !needed.Contains(x) && !laterItems.Contains(x) && !_data.NoSlot.Contains(x)).ToList();
                    if (weaponNeeds == null || missing.Count < weaponNeeds.Count) weaponNeeds = missing;
                }
            }
            // A new weapon that evolves only in unions: the weapons its easiest union still needs
            // beyond the ones kept free already. All of them need a slot at once.
            List<string> partnersNeeded = null;
            if (isWeapon && isNew)
            {
                List<EvolutionEntry> own = _data.Evolutions
                    .Where(e => e.Weapons.Any(x => x.Id == id) && !me.Weapons.Contains(e.Result) && Applies(e)).ToList();
                if (own.Count > 0 && own.All(e => e.Weapons.Count > 1))
                    partnersNeeded = own
                        .Select(e => e.Weapons.Where(x => x.Id != id).SelectMany(x => SlotWeapons(x.Id, me, inGame))
                            .Where(x => x != id && !neededWeapons.Contains(x) && !laterWeapons.Contains(x)).Distinct().ToList())
                        .OrderBy(x => x.Count).First();
            }

            // The second and third evolution of a new weapon, if there is room for the whole way next
            // to what your other weapons need. Not for a partner: its evolution counted above.
            if (isWeapon && isNew && !neededWeapons.Contains(id) && !later.ContainsKey(id))
            {
                var (points, last) = PotentialOf(id, needed.Concat(laterItems), neededWeapons.Concat(laterWeapons),
                    me, team, inGame, Applies, laterFreeWeapons, freePassives);
                if (points > 0) Add("potential", points, T("später möglich: ", "possible later: ") + Name(last));
            }

            // The character's recommendation weighs most after evolutions: core 4, good 3, optional 2,
            // so a good recommendation alone is an A.
            int priority = Priority(me, id);
            if (priority > 0) Add("character", 5 - priority, T("empfohlen", "recommended"));

            // The character's own bonus.
            if (profile != null)
            {
                if (isWeapon)
                {
                    HashSet<string> scales = ScalesOf(id);
                    List<string> fits = profile.Boosts.Where(s => scales.Contains(s) && !Universal.Contains(s)).ToList();
                    List<string> hurts = profile.Lacks.Where(s => scales.Contains(s) && !Universal.Contains(s)).ToList();
                    if (fits.Count > 0) Add("bonus", Math.Min(MaxBonus, fits.Count), T("Bonus: ", "bonus: ") + StatList(fits));
                    if (hurts.Count > 0) Add("weakness", -1, T("Schwäche: ", "weakness: ") + StatList(hurts));
                    if (profile.Weapons.Contains(id)) Add("ability", AbilityWeapon, T("Charakterfähigkeit", "character ability"));
                }
                else
                {
                    HashSet<string> raises = RaisesOf(id, gameId);
                    List<string> feeds = profile.Uses.Where(raises.Contains).ToList();
                    List<string> offsets = profile.Lacks.Where(raises.Contains).ToList();
                    if (feeds.Count > 0) Add("ability", 2, T("Fähigkeit: ", "ability: ") + StatList(feeds));
                    else if (offsets.Count > 0) Add("ability", 1, T("gleicht aus: ", "offsets: ") + StatList(offsets));
                }
            }

            // Build: does the choice fit your weapons and items, and the build the run is heading for?
            if (!isWeapon)
            {
                HashSet<string> raises = RaisesOf(id, gameId);
                List<string> boosted = me.Weapons.Where(x => ScalesOf(x).Overlaps(raises)).ToList();
                List<string> planned = plan.Weapons.Where(x => ScalesOf(x).Overlaps(raises)).ToList();
                double points = boosted.Count * Owned + planned.Count * Planned;
                if (points > 0)
                    Add("build", Math.Min(MaxBuild, points), boosted.Count > 0
                        ? T("verstärkt ", "boosts ") + NameList(boosted)
                        : T("passt zum Build: ", "fits the build: ") + NameList(planned), owned: boosted.Count > 0);
            }
            else
            {
                HashSet<string> scales = ScalesOf(id);
                double points = 0;
                var uses = new List<string>();
                var fits = new List<string>();
                foreach (string item in me.Passives)
                {
                    double match = Match(item, scales);
                    if (match > 0) { points += match * Owned; uses.Add(item); }
                }
                foreach (string item in plan.Passives)
                {
                    double match = Match(item, scales);
                    if (match > 0) { points += match * Planned; fits.Add(item); }
                }
                if (points > 0)
                    Add("build", Math.Min(MaxBuild, points), uses.Count > 0
                        ? T("nutzt ", "uses ") + NameList(uses)
                        : T("passt zum Build: ", "fits the build: ") + NameList(fits), owned: uses.Count > 0);
            }

            // Does the choice bring an evolution closer? Then that evolution counts only once:
            // not again through the community tier of what the weapon evolves into.
            bool evolves = found.Any(f => (f.check == "evolution" && f.points >= 3) || (f.check == "pairing" && f.points >= 2));
            int tier = CommunityTier(id, me, Applies, out string via, viaEvolution: !evolves);
            if (tier > 0)
                Add("community", tier == 1 ? 2 : tier == 2 ? 1.5 : 1,
                    via == null ? T("Community", "community") : T("Community: ", "community: ") + Name(via));

            // An item whose stats do nothing for the character (armor for one who can't be damaged),
            // unless an evolution or the build plan wants it.
            if (!isWeapon && profile != null && profile.Ignores.Count > 0 && !evolves && !plan.Passives.Contains(id))
            {
                HashSet<string> raises = RaisesOf(id, gameId);
                if (raises.Count > 0 && raises.All(profile.Ignores.Contains))
                    Add("useless", -2, T("wirkt nicht: ", "no effect: ") + StatList(raises));
            }

            // Slots: does the choice take a slot that something more important needs? Only the
            // first finding counts.
            bool takesSlot = isNew && (isWeapon || !_data.NoSlot.Contains(id));
            int free = isWeapon ? freeWeapons : freePassives;
            // Worth the last slot: brings an evolution closer, is a core or good recommendation, or
            // fits what you have (a weapon that evolves with your items; an item your build wants).
            bool worthLastSlot = evolves || (priority >= 1 && priority <= 2)
                || (isWeapon ? found.Any(f => f.check == "pairing" || f.check == "ability" || f.check == "evolution") : plan.Passives.Contains(id));
            if (isWeapon && takesSlot && !neededWeapons.Contains(id) && freeWeapons - 1 < neededWeapons.Count)
                Add("slots", -2, T("kein Platz mehr für ", "no room left for ") + NameList(neededWeapons));
            else if (!isWeapon && takesSlot && !needed.Contains(id) && freePassives - 1 < needed.Count)
                Add("slots", -2, T("kein Platz mehr für ", "no room left for ") + NameList(needed));
            // The same for the second and third evolution, with less weight: they are further off.
            else if (isWeapon && takesSlot && !neededWeapons.Contains(id) && !laterWeapons.Contains(id)
                     && laterWeapons.Count > 0 && laterFreeWeapons - 1 < neededWeapons.Count + laterWeapons.Count)
                Add("slots", -1, T("später kein Platz für ", "later no room for ") + NameList(laterWeapons));
            else if (!isWeapon && takesSlot && !needed.Contains(id) && !laterItems.Contains(id)
                     && laterItems.Count > 0 && freePassives - 1 < needed.Count + laterItems.Count)
                Add("slots", -1, T("später kein Platz für ", "later no room for ") + NameList(laterItems));
            else if (isWeapon && takesSlot && weaponNeeds != null && weaponNeeds.Count > 0 && freePassives - needed.Count - laterItems.Count < weaponNeeds.Count)
                Add("slots", -1, T("kein Platz für ", "no room for ") + NameList(weaponNeeds));
            else if (isWeapon && takesSlot && partnersNeeded != null && partnersNeeded.Count > 0
                     && freeWeapons - 1 - neededWeapons.Concat(laterWeapons).Count(x => x != id) < partnersNeeded.Count)
                Add("slots", -1, T("kein Platz für ", "no room for ") + NameList(partnersNeeded));
            else if (takesSlot && free == 1 && !worthLastSlot)
                Add("slots", -1, isWeapon ? T("letzter Waffen-Slot", "last weapon slot") : T("letzter Item-Slot", "last item slot"));
            else if (!isNew && free <= 2)
                Add("slots", free <= 1 ? 1 : 0.5, T("kein neuer Slot", "no new slot"));

            double score = found.Sum(f => f.points);
            string grade = score >= ForA ? "A" : score >= ForB ? "B" : score >= ForC ? "C" : "D";
            if (evolves)
            {
                // Evolution first: at least A; A+ if it also fits your build or the character.
                bool fits = found.Any(f => f.check == "character")
                    || found.Any(f => f.check == "build" && f.owned)
                    || found.Any(f => (f.check == "bonus" || f.check == "ability") && f.points > 0);
                grade = fits ? "A+" : "A";
            }
            var positive = found.Where(f => f.points > 0).OrderByDescending(f => f.points).Take(2);
            var warning = found.Where(f => f.points < 0);
            string reason = grade == "D" && !warning.Any() ? null
                : string.Join(" · ", positive.Concat(warning).Select(f => f.reason));

            // Clear advice from the wiki against this choice for the character: always D, last.
            if (me.Character != null && _data.Avoid.TryGetValue(me.Character, out var avoided)
                && avoided.TryGetValue(id, out Dictionary<string, string> why))
            {
                grade = "D";
                score = -1;
                string text = (_german && why.TryGetValue("de", out string de) ? de : null) ?? (why.TryGetValue("en", out string en) ? en : "");
                reason = T("meiden: ", "avoid: ") + text;
            }
            rows.Add(new OfferRow { Item = MakeIcon(id, 0), Grade = grade, Reason = reason, Score = score, Evolves = evolves && score >= 0, Recommended = priority });
        }
        // Evolution first, then by points; at equal points a recommended choice first (the better
        // priority first); otherwise the game's order (OrderBy is stable).
        return rows.OrderByDescending(r => r.Evolves).ThenByDescending(r => r.Score)
            .ThenBy(r => r.Recommended > 0 ? r.Recommended : int.MaxValue).ToList();
    }

    /// <summary>Stats almost every weapon uses (over 90%): they tell weapons apart only a little.</summary>
    private static readonly string[] Universal = { "might", "cooldown" };

    // How much an item helps a weapon with these stats: 1, or 0.5 if it only raises Might or
    // Cooldown, 0 if none of its stats affect the weapon.
    private double Match(string item, HashSet<string> weaponStats)
    {
        HashSet<string> raises = RaisesOf(item, GameId(item));
        raises.IntersectWith(weaponStats);
        if (raises.Count == 0) return 0;
        return raises.All(s => Universal.Contains(s)) ? 0.5 : 1;
    }

    /// <summary>What the build still wants, beyond what you have.</summary>
    private sealed class BuildPlan
    {
        /// <summary>
        /// Passive items: the character's recommended ones, the ones its bonus wants, the partners
        /// for evolutions of your weapons and for the evolutions a step later (LaterNeeds).
        /// </summary>
        public readonly List<string> Passives = new();
        /// <summary>Weapons recommended for the character.</summary>
        public readonly List<string> Weapons = new();
    }

    /// <summary>
    /// The weapons that still need a slot of their own before you can have `weapon`. An evolved
    /// weapon grows out of its base weapon in that weapon's slot (Bloody Tear from the Whip, which
    /// Fuwalafuwaloo needs next to Vento Sacro): it needs no slot if you have the base weapon,
    /// otherwise the base weapon needs one. Also over several steps (Tri-Bracelet from
    /// Bi-Bracelet from Bracelet).
    /// </summary>
    private IEnumerable<string> SlotWeapons(string weapon, PlayerItems me, Func<string, bool> inGame, int depth = 0)
    {
        if (me.Weapons.Contains(weapon)) return Enumerable.Empty<string>();
        EvolutionEntry source = Recipe(weapon, me, inGame, depth);
        if (source == null) return new[] { weapon };
        return source.Weapons.SelectMany(w => SlotWeapons(w.Id, me, inGame, depth + 1));
    }

    /// <summary>
    /// What you still need for a weapon you don't have: the weapon itself, or if it is an evolved
    /// weapon, the weapons and items of its recipe, over several steps (Bloody Tear: Whip and
    /// Hollow Heart).
    /// </summary>
    private IEnumerable<string> Ingredients(string weapon, PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame, int depth = 0)
    {
        if (me.Weapons.Contains(weapon)) return Enumerable.Empty<string>();
        EvolutionEntry source = Recipe(weapon, me, inGame, depth);
        if (source == null) return new[] { weapon };
        return source.Weapons.SelectMany(w => Ingredients(w.Id, me, team, inGame, depth + 1))
            .Concat(source.Passives.Select(p => p.Id)
                .Where(p => !me.Passives.Contains(p) && (team == null || !team.Any(t => t.Passives.Contains(p)))));
    }

    // The weapons among missing ingredients that need a slot of their own (see SlotWeapons).
    private List<string> SlotWeaponsOf(IEnumerable<Icon> parts, PlayerItems me, Func<string, bool> inGame) =>
        parts.Where(x => !x.Owned && _data.Weapons.ContainsValue(x.Id))
            .SelectMany(x => SlotWeapons(x.Id, me, inGame)).Distinct().ToList();

    // The items among missing ingredients that need a slot, also those an evolved weapon among
    // them is made with (Hollow Heart for Bloody Tear, which Fuwalafuwaloo needs).
    private List<string> SlotItemsOf(IEnumerable<Icon> parts, PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame) =>
        parts.Where(x => !x.Owned)
            .SelectMany(x => _data.Weapons.ContainsValue(x.Id) ? Ingredients(x.Id, me, team, inGame) : new[] { x.Id })
            .Where(x => _data.Passives.ContainsValue(x) && !_data.NoSlot.Contains(x)).Distinct().ToList();

    /// <summary>
    /// The new slots a chain of evolutions takes, step by step. An evolved weapon stays in the slot
    /// of its base weapon, and items stay after an evolution, so both add up over the steps.
    /// </summary>
    private sealed class SlotPath
    {
        public HashSet<string> Weapons = new();
        public HashSet<string> Items = new();
        public bool Fits(int freeWeapons, int freeItems) => Weapons.Count <= freeWeapons && Items.Count <= freeItems;
    }

    // The slots after one more evolution with these other ingredients.
    private SlotPath Advance(SlotPath path, List<Icon> parts, PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame) => new()
    {
        Weapons = new HashSet<string>(path.Weapons.Concat(SlotWeaponsOf(parts, me, inGame))),
        Items = new HashSet<string>(path.Items.Concat(SlotItemsOf(parts, me, team, inGame))),
    };

    // Weapon slots that unions of weapons you already have will free: a union removes all its
    // weapons and adds one (wiki, "Evolution"). Weapons for later evolutions can wait for them.
    private static int SlotsFreedByUnions(List<WeaponRow> rows, PlayerItems me) => rows
        .Where(r => r.Evolution != null && r.Evolution.Kind == "union" && r.Evolution.Weapons.All(w => me.Weapons.Contains(w.Id)))
        .Select(r => r.Evolution).Distinct().Sum(e => e.Weapons.Count - 1);

    // Slots to keep free for the second and third evolution of your weapons, along the way the
    // overlay shows ("then: ..."). First come the next evolutions (`needed`), then all second
    // evolutions, then the third ones; what doesn't fit next to the rest is not kept free.
    private (List<string> items, List<string> weapons) LaterSlots(List<WeaponRow> next, List<string> needed, List<string> neededWeapons,
        PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame, int laterFreeWeapons, int freePassives)
    {
        var items = new List<string>();
        var weapons = new List<string>();
        var paths = new Dictionary<WeaponRow, SlotPath>();
        foreach (WeaponRow row in next)
            if (row.Evolution != null) paths[row] = Advance(new SlotPath(), row.Parts, me, team, inGame);
        for (int i = 0; i < MaxFollowUps; i++)
        {
            foreach (WeaponRow row in next)
            {
                if (!paths.TryGetValue(row, out SlotPath path)) continue;
                EvolutionStep step = i < row.Next.Count ? row.Next[i] : null;
                if (step == null || !Obtainable(step.Evolution, me, team, inGame)) { paths.Remove(row); continue; }
                SlotPath after = Advance(path, step.Parts, me, team, inGame);
                List<string> newWeapons = after.Weapons.Where(x => !neededWeapons.Contains(x) && !weapons.Contains(x)).ToList();
                List<string> newItems = after.Items.Where(x => !needed.Contains(x) && !items.Contains(x)).ToList();
                if (neededWeapons.Count + weapons.Count + newWeapons.Count > laterFreeWeapons
                    || needed.Count + items.Count + newItems.Count > freePassives) { paths.Remove(row); continue; }
                weapons.AddRange(newWeapons);
                items.AddRange(newItems);
                paths[row] = after;
            }
        }
        return (items, weapons);
    }

    // What a new weapon can become after its first evolution: points for the best way whose
    // evolutions all fit into the slots your other weapons leave, and the last weapon on it.
    private (double points, string last) PotentialOf(string id, IEnumerable<string> keptItems, IEnumerable<string> keptWeapons,
        PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame, Func<EvolutionEntry, bool> applies, int laterFreeWeapons, int freePassives)
    {
        // As if you had taken it.
        var then = new PlayerItems { Index = me.Index, Character = me.Character };
        then.Weapons.AddRange(me.Weapons);
        then.Passives.AddRange(me.Passives);
        foreach (KeyValuePair<string, int> level in me.Levels) then.Levels[level.Key] = level.Value;
        then.Weapons.Add(id);
        then.Levels["w:" + id] = 1;
        List<PlayerItems> others = team?.Select(x => x == me ? then : x).ToList();

        (double points, string last) Walk(string from, SlotPath path, HashSet<string> seen, int depth)
        {
            (double points, string last) best = (0, null);
            foreach (EvolutionEntry e in _data.Evolutions)
            {
                if (!e.Weapons.Any(w => w.Id == from) || then.Weapons.Contains(e.Result) || seen.Contains(e.Result) || !applies(e)) continue;
                List<Icon> parts = Check(e, from, then, others).Parts;
                SlotPath after = Advance(path, parts, then, others, inGame);
                if (!after.Fits(laterFreeWeapons, freePassives)) continue;
                double own = depth == 0 ? 0 : parts.Count > 0 && parts.All(x => x.Owned) ? PotentialOwned : Potential;
                (double points, string last) further = depth < MaxFollowUps
                    ? Walk(e.Result, after, new HashSet<string>(seen) { e.Result }, depth + 1) : (0, null);
                if (own + further.points > best.points) best = (own + further.points, further.last ?? e.Result);
            }
            return best;
        }
        // The weapon itself takes a slot too.
        var start = new SlotPath { Weapons = new HashSet<string>(keptWeapons) { id }, Items = new HashSet<string>(keptItems) };
        var result = Walk(id, start, new HashSet<string> { id }, 0);
        return (Math.Min(MaxPotential, result.points), result.last);
    }

    // The recipe for an evolved weapon: the one that needs the fewest weapons you don't have.
    // null for a base weapon (and after 4 steps).
    private EvolutionEntry Recipe(string weapon, PlayerItems me, Func<string, bool> inGame, int depth) =>
        depth >= 4 ? null : _data.Evolutions
            .Where(e => e.Result == weapon && InGame(e, inGame)
                && (e.Characters == null || (me.Character != null && e.Characters.Contains(me.Character))))
            .OrderBy(e => e.Weapons.Count(w => !me.Weapons.Contains(w.Id)))
            .FirstOrDefault();

    // Ingredients for evolutions that need another evolution first, with points and reason:
    //  - what comes after the next evolution of your weapons, up to MaxFollowUps steps (Valmanway
    //    for Million Cut while you have the Knife, which first becomes Thousand Edge);
    //  - what an evolved weapon is made of that an evolution of your weapons needs (Whip and
    //    Hollow Heart for Bloody Tear, which Fuwalafuwaloo needs next to Vento Sacro).
    // A missing weapon or item: LaterPoints, ThirdPoints for the third evolution; a level an item
    // you have still needs: LaterMax. Only evolutions that still fit into your slots, counted over
    // all steps (SlotPath).
    private Dictionary<string, (double points, string reason)> LaterNeeds(PlayerItems me, List<PlayerItems> team,
        Func<string, bool> inGame, Func<EvolutionEntry, bool> applies, int freeWeapons, int laterFreeWeapons, int freePassives)
    {
        var later = new Dictionary<string, (double points, string reason)>();
        void Note(string id, double points, string reason)
        {
            if (!later.TryGetValue(id, out var old) || points > old.points) later[id] = (points, reason);
        }
        void Walk(string from, SlotPath before, HashSet<string> seen, int depth)
        {
            foreach (EvolutionEntry e in _data.Evolutions)
            {
                if (!e.Weapons.Any(w => w.Id == from) || me.Weapons.Contains(e.Result) || seen.Contains(e.Result) || !applies(e)) continue;
                CheckResult r = Check(e, from, me, team);
                SlotPath path = Advance(before, r.Parts, me, team, inGame);
                if (!path.Fits(depth == 0 ? freeWeapons : laterFreeWeapons, freePassives)) continue;
                double points = depth > 1 ? ThirdPoints : LaterPoints;
                string reason = T("später für ", "later for ") + Name(e.Result);
                foreach (Icon p in r.Parts)
                {
                    if (!p.Owned && _data.Weapons.ContainsValue(p.Id))
                        foreach (string x in Ingredients(p.Id, me, team, inGame))
                            if (x != p.Id) Note(x, points, reason);
                    if (depth == 0) continue; // the next evolution itself counts in GradeOffers
                    if (!p.Owned) Note(p.Id, points, reason);
                    else if (p.NeedsMax && p.From == null) Note(p.Id, LaterMax, T("später Max für ", "later max for ") + Name(e.Result));
                }
                if (depth < MaxFollowUps) Walk(e.Result, path, new HashSet<string>(seen) { e.Result }, depth + 1);
            }
        }
        foreach (string weapon in me.Weapons) Walk(weapon, new SlotPath(), new HashSet<string> { weapon }, 0);
        return later;
    }

    private BuildPlan Plan(PlayerItems me, Func<string, bool> inGame, IEnumerable<string> later)
    {
        var plan = new BuildPlan();
        Dictionary<string, Dictionary<string, string>> avoided =
            me.Character != null && _data.Avoid.TryGetValue(me.Character, out var a) ? a : null;
        bool Wanted(string id) => (avoided == null || !avoided.ContainsKey(id)) && Obtainable(id, me);

        if (me.Character != null && _data.Recommendations.TryGetValue(me.Character, out Dictionary<string, int> recs))
        {
            foreach (KeyValuePair<string, int> rec in recs.OrderBy(kv => kv.Value))
            {
                if (!Wanted(rec.Key)) continue;
                if (_data.Passives.ContainsValue(rec.Key)) { if (!me.Passives.Contains(rec.Key)) plan.Passives.Add(rec.Key); }
                else if (_data.Weapons.ContainsValue(rec.Key) && !me.Weapons.Contains(rec.Key)) plan.Weapons.Add(rec.Key);
            }
        }
        // The character's own bonus: items that feed its ability or make up for a weakness, and the
        // weapons it names.
        CharacterProfile profile = Profile(me.Character);
        if (profile != null)
        {
            foreach (string item in profile.Uses.Concat(profile.Lacks).SelectMany(ItemsFor))
                if (!me.Passives.Contains(item) && !plan.Passives.Contains(item) && Wanted(item)) plan.Passives.Add(item);
            foreach (string weapon in profile.Weapons)
                if (!me.Weapons.Contains(weapon) && !plan.Weapons.Contains(weapon) && Wanted(weapon)) plan.Weapons.Add(weapon);
        }
        foreach (string weapon in me.Weapons)
        {
            foreach (EvolutionEntry e in _data.Evolutions)
            {
                if (!e.Weapons.Any(x => x.Id == weapon) || me.Weapons.Contains(e.Result) || !InGame(e, inGame)) continue;
                if (e.Characters != null && (me.Character == null || !e.Characters.Contains(me.Character))) continue;
                foreach (Ingredient p in e.Passives)
                    if (!me.Passives.Contains(p.Id) && !plan.Passives.Contains(p.Id) && Wanted(p.Id)) plan.Passives.Add(p.Id);
            }
        }
        // Items for the evolutions a step later.
        foreach (string item in later)
            if (_data.Passives.ContainsValue(item) && !me.Passives.Contains(item) && !plan.Passives.Contains(item) && Wanted(item))
                plan.Passives.Add(item);
        return plan;
    }

    // Stats a passive item raises: from the app's data (Spinach -> might, ...), otherwise from
    // the game's data (area, amount, duration, speed).
    private HashSet<string> RaisesOf(string id, string gameId)
    {
        var stats = new HashSet<string>(WeaponStats.Raises(gameId));
        if (id != null && _data.ItemStats.TryGetValue(id, out List<string> fromApp)) stats.UnionWith(fromApp);
        return stats;
    }

    // At most two names, then "+1" etc., so the reason stays short.
    private string NameList(List<string> ids) =>
        string.Join(", ", ids.Take(2).Select(Name)) + (ids.Count > 2 ? $" +{ids.Count - 2}" : "");

    // Stats a weapon scales with: from the wiki (app data) if it lists them, otherwise from the
    // game's level-ups. An evolved weapon without either also counts with the weapons it came from.
    private HashSet<string> ScalesOf(string id)
    {
        if (_data.Scales.TryGetValue(id, out List<string> fromWiki) && fromWiki.Count > 0) return new HashSet<string>(fromWiki);
        HashSet<string> own = WeaponStats.Scales(GameId(id));
        if (own.Count > 0) return new HashSet<string>(own);
        var inherited = new HashSet<string>();
        foreach (EvolutionEntry e in _data.Evolutions)
            if (e.Result == id)
                foreach (Ingredient w in e.Weapons)
                    inherited.UnionWith(WeaponStats.Scales(GameId(w.Id)));
        return inherited;
    }

    // General strength from the community tier lists (1 to 3, 0 = none). A weapon also counts
    // with the tier of what it can evolve into for this character; `via` names that result.
    private int CommunityTier(string id, PlayerItems me, Func<EvolutionEntry, bool> applies, out string via, bool viaEvolution = true)
    {
        via = null;
        int best = _data.Community.TryGetValue(id, out int own) && own >= 1 && own <= 3 ? own : 0;
        if (!viaEvolution || !_data.Weapons.ContainsValue(id)) return best;
        foreach (EvolutionEntry e in _data.Evolutions)
        {
            if (!e.Weapons.Any(w => w.Id == id) || me.Weapons.Contains(e.Result) || !applies(e)) continue;
            if (_data.Community.TryGetValue(e.Result, out int tier) && tier >= 1 && tier <= 3 && (best == 0 || tier < best))
            {
                best = tier;
                via = e.Result;
            }
        }
        return best;
    }

    // Recommendation for the character: 1 to 3, 0 = none. An evolved weapon takes the best
    // priority of the weapons it evolved from.
    private int Priority(PlayerItems me, string id)
    {
        if (me.Character == null || !_data.Recommendations.TryGetValue(me.Character, out Dictionary<string, int> items)) return 0;
        int best = items.TryGetValue(id, out int own) ? own : 0;
        void Take(int prio) { if (prio >= 1 && prio <= 3 && (best == 0 || prio < best)) best = prio; }
        // An evolved weapon counts with the priority of the weapons it comes from.
        foreach (EvolutionEntry e in _data.Evolutions)
        {
            if (e.Result != id) continue;
            foreach (Ingredient w in e.Weapons)
                if (items.TryGetValue(w.Id, out int prio)) Take(prio);
        }
        // A weapon counts with the priority of what it evolves into, also over several steps:
        // Thousand Edge recommended -> Knife; Tri-Bracelet -> Bi-Bracelet -> Bracelet. Not of what
        // you already have: with Death Spiral, the Axe leads nowhere.
        Take(PriorityOfResults(id, items, me, 0));
        return best >= 1 && best <= 3 ? best : 0;
    }

    // The best priority among the weapons `id` evolves into (directly or later), 0 if none.
    private int PriorityOfResults(string id, Dictionary<string, int> items, PlayerItems me, int depth)
    {
        if (depth >= 4) return 0;
        int best = 0;
        foreach (EvolutionEntry e in _data.Evolutions)
        {
            if (!e.Weapons.Any(w => w.Id == id) || me.Weapons.Contains(e.Result)) continue;
            int prio = items.TryGetValue(e.Result, out int own) ? own : 0;
            int later = PriorityOfResults(e.Result, items, me, depth + 1);
            foreach (int p in new[] { prio, later })
                if (p >= 1 && p <= 3 && (best == 0 || p < best)) best = p;
        }
        return best;
    }

    private CharacterProfile Profile(string character) =>
        character != null && _data.Profiles.TryGetValue(character, out CharacterProfile p) ? p : null;

    // The passive items that raise a stat (Wings for move speed ...), from the app's stat items.
    private IEnumerable<string> ItemsFor(string stat) =>
        _data.ItemStats.Where(kv => kv.Value.Contains(stat)).Select(kv => kv.Key);

    // Stat names as the app shows them (src/i18n/strings.ts, "stat").
    private static readonly Dictionary<string, (string de, string en)> StatNames = new()
    {
        ["might"] = ("Macht", "Might"), ["area"] = ("Fläche", "Area"), ["speed"] = ("Geschwindigkeit", "Speed"),
        ["duration"] = ("Dauer", "Duration"), ["amount"] = ("Anzahl", "Amount"), ["cooldown"] = ("Abklingzeit", "Cooldown"),
        ["luck"] = ("Glück", "Luck"), ["maxHealth"] = ("Max. Gesundheit", "Max Health"), ["recovery"] = ("Erholung", "Recovery"),
        ["armor"] = ("Rüstung", "Armor"), ["moveSpeed"] = ("Bewegungsgeschwindigkeit", "Move Speed"), ["magnet"] = ("Magnet", "Magnet"),
        ["growth"] = ("Wachstum", "Growth"), ["greed"] = ("Gier", "Greed"), ["curse"] = ("Fluch", "Curse"),
        ["revival"] = ("Wiederbelebung", "Revival"),
    };

    private string StatList(IEnumerable<string> stats) =>
        string.Join(", ", stats.Select(s => StatNames.TryGetValue(s, out var n) ? T(n.de, n.en) : s));

    // What the result of an evolution can become afterwards: evolutions with it as a weapon
    // (mostly unions, e.g. Mannajja + Arrow of Goth -> Dies Irae).
    private List<EvolutionStep> FollowUps(string weapon, string result, PlayerItems me, List<PlayerItems> team, Func<string, bool> inGame)
    {
        var steps = new List<EvolutionStep>();
        var visited = new HashSet<string> { weapon, result };
        string current = result;
        for (int i = 0; i < MaxFollowUps; i++)
        {
            string from = current;
            CheckResult next = _data.Evolutions
                .Where(e => e.Weapons.Any(w => w.Id == from))
                .Where(e => e.Characters == null || (me.Character != null && e.Characters.Contains(me.Character)))
                .Where(e => !visited.Contains(e.Result) && !me.Weapons.Contains(e.Result))
                .Where(e => InGame(e, inGame))
                .Select(e => Check(e, from, me, team))
                .OrderBy(r => r.Missing * 10 + r.NotMax)
                .FirstOrDefault();
            if (next == null) break;
            steps.Add(new EvolutionStep
            {
                Evolution = next.Evolution, Parts = next.Parts, Result = MakeIcon(next.Evolution.Result, 0),
                Need = Need(i + 2, next, from, me, inGame),
            });
            current = next.Evolution.Result;
            visited.Add(current);
        }
        return steps;
    }

    // Only evolutions whose weapons and items all exist in the game: content from DLCs that are
    // not installed is missing from the game's data.
    private bool InGame(EvolutionEntry e, Func<string, bool> inGame)
    {
        if (inGame == null) return true;
        bool Has(string id) => !_data.Names.TryGetValue(id, out NameEntry n) || n.G == null || inGame(n.G);
        return Has(e.Result) && e.Weapons.All(w => Has(w.Id)) && e.Passives.All(p => Has(p.Id));
    }

    private sealed class CheckResult
    {
        public EvolutionEntry Evolution;
        public List<Icon> Parts = new();
        public int Missing;
        public int NotMax;
        public bool WeaponNeedsMax;
    }

    private CheckResult Check(EvolutionEntry e, string weapon, PlayerItems me, List<PlayerItems> team)
    {
        var r = new CheckResult { Evolution = e };
        bool AtMax(string id, int level) => MaxLevel(id) <= 1 || level >= MaxLevel(id);

        foreach (Ingredient w in e.Weapons)
        {
            bool owned = me.Weapons.Contains(w.Id);
            int level = owned ? me.Levels["w:" + w.Id] : 0;
            bool needsMax = owned && w.Max && !AtMax(w.Id, level);
            if (!owned) r.Missing++;
            if (needsMax) r.NotMax++;
            if (w.Id == weapon) { r.WeaponNeedsMax = needsMax; continue; }
            Icon icon = MakeIcon(w.Id, level);
            icon.Owned = owned;
            icon.NeedsMax = needsMax;
            r.Parts.Add(icon);
        }

        foreach (Ingredient p in e.Passives)
        {
            // Own item first, otherwise another player's (highest level).
            PlayerItems holder = me.Passives.Contains(p.Id) ? me : null;
            if (holder == null && team != null)
                holder = team.Where(t => t != me && t.Passives.Contains(p.Id))
                             .OrderByDescending(t => t.Levels["p:" + p.Id]).FirstOrDefault();
            int level = holder != null ? holder.Levels["p:" + p.Id] : 0;
            bool needsMax = holder != null && p.Max && !AtMax(p.Id, level);
            if (holder == null) r.Missing++;
            if (needsMax) r.NotMax++;
            Icon icon = MakeIcon(p.Id, level);
            icon.Owned = holder != null;
            icon.NeedsMax = needsMax;
            if (holder != null && holder != me) icon.From = $"P{holder.Index + 1}";
            r.Parts.Add(icon);
        }
        return r;
    }
}
