// Level-up grades with the real app data (cheatsheet-data.json, see README) for a few
// characters and builds. Prints grade, score and reason per offered card.
using System;
using System.Collections.Generic;
using System.Linq;
using VSCheatsheetBridge;

public static class GradingTest
{
    static CheatsheetData Data;
    static string G(string appId) => Data.Weapons.Concat(Data.Passives).First(kv => kv.Value == appId).Key;
    static ItemSnapshot I(string appId, int level) => new() { Type = G(appId), Level = level };

    /// <summary>Which game IDs the game has (DLCs installed); null: all.</summary>
    static Func<string, bool> InGame;
    /// <summary>A second player in co-op whose items count for evolutions (shared items); null: alone.</summary>
    static PlayerSnapshot Partner;
    /// <summary>Also print the overlay's weapon rows.</summary>
    static bool ShowRows;

    /// <summary>Prints the overlay's "Next up" list.</summary>
    static void Steps(string title, string character, List<ItemSnapshot> weapons, List<ItemSnapshot> passives, Func<string, PoolState> pool = null)
    {
        var snap = new RunSnapshot { InRun = true };
        snap.Players.Add(new PlayerSnapshot { Index = 0, Character = character, Weapons = weapons, Passives = passives });
        Console.WriteLine($"--- Next up: {title}");
        int n = 0;
        var panel = Plugin.Advisor.Build(snap, true, InGame, pool: pool)[0];
        foreach (var s in panel.Steps) Console.WriteLine($"  {++n}. {s.Text,-22} {s.Reason}");
        if (panel.Unlocks.Count > 0) Console.WriteLine("  " + panel.UnlocksTitle);
        foreach (var s in panel.Unlocks) Console.WriteLine($"  - {s.Text}: {s.Reason}");
    }

    // Every weapon's way in words, as the overlay shows it.
    static void Chain(string title, string character, List<ItemSnapshot> weapons, List<ItemSnapshot> passives, Func<string, PoolState> pool = null)
    {
        var snap = new RunSnapshot { InRun = true };
        snap.Players.Add(new PlayerSnapshot { Index = 0, Character = character, Weapons = weapons, Passives = passives });
        Console.WriteLine($"--- Steps: {title}");
        foreach (var r in Plugin.Advisor.Build(snap, true, InGame, pool: pool)[0].Rows)
        {
            Console.WriteLine($"  {r.Weapon.Name} {r.Weapon.Level}/{r.Weapon.Max}{(r.Need == null ? ": " + r.StatusText : "")}");
            if (r.Need != null) Console.WriteLine("    " + r.Need);
            foreach (var s in r.Next) Console.WriteLine("    " + s.Need);
        }
    }

    static void Run(string title, string character, List<ItemSnapshot> weapons, List<ItemSnapshot> passives, params string[] offers)
    {
        var snap = new RunSnapshot { InRun = true };
        var p = new PlayerSnapshot { Index = 0, Character = character, Weapons = weapons, Passives = passives };
        p.Offers.AddRange(offers.Select(G));
        snap.Players.Add(p);
        if (Partner != null) snap.Players.Add(Partner);
        var panel = Plugin.Advisor.Build(snap, true, InGame)[0];
        Console.WriteLine($"--- {title}");
        if (ShowRows)
            foreach (var r in panel.Rows) Console.WriteLine($"  = {r.Weapon.Name} -> {r.Result?.Name ?? "-"}: {r.StatusText}");
        foreach (var o in panel.Offers) Console.WriteLine($"  {o.Grade,-2} {o.Score,4:0.##}  {o.Item.Name,-22} {o.Reason}");
    }

    public static void Run()
    {
        Plugin.Logger = new BepInEx.Logging.ManualLogSource();
        Data = CheatsheetData.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "cheatsheet-data.json"));
        Plugin.Advisor = new EvolutionAdvisor(Data, "en");
        // Shape of the game's weapon data, values made up.
        string json = "{" + string.Join(",", new[] {
            $"\"{G("knife")}\":[{{\"level\":1,\"amount\":1}},{{\"amount\":1}},{{\"power\":5}}]",
            $"\"{G("whip")}\":[{{\"level\":1}},{{\"amount\":1}},{{\"area\":0.1}}]",
            $"\"{G("garlic")}\":[{{\"level\":1}},{{\"area\":0.4}},{{\"power\":2}}]",
            $"\"{G("king-bible")}\":[{{\"level\":1}},{{\"amount\":1}},{{\"duration\":0.5}},{{\"speed\":0.3}}]",
            $"\"{G("duplicator")}\":[{{\"level\":1,\"isPowerUp\":true,\"amount\":1}}]",
            $"\"{G("candelabrador")}\":[{{\"level\":1,\"isPowerUp\":true,\"area\":0.1}}]",
            $"\"{G("spinach")}\":[{{\"level\":1,\"isPowerUp\":true,\"power\":0.1}}]",
            $"\"{G("spellbinder")}\":[{{\"level\":1,\"isPowerUp\":true,\"duration\":0.1}}]",
        }) + "}";
        using (var doc = System.Text.Json.JsonDocument.Parse(json)) WeaponStats.Read(doc.RootElement);

        Run("Slots: Antonio, Whip, 5 items without Hollow Heart (1 slot left)", "ANTONIO", new() { I("whip", 4) },
            new() { I("spinach", 1), I("armor", 1), I("wings", 1), I("clover", 1), I("crown", 1) },
            "candelabrador", "hollow-heart", "king-bible", "whip");
        Run("Slots: Antonio, Whip, 6 items incl. Hollow Heart (full)", "ANTONIO", new() { I("whip", 4) },
            new() { I("hollow-heart", 1), I("armor", 1), I("wings", 1), I("clover", 1), I("crown", 1), I("attractorb", 1) },
            "axe", "garlic", "whip", "armor");
        Run("Slots: Alucard with 5 weapons, upgrade vs new", "TP_ALUCARD", new() { I("alucart-sworb", 3), I("knife", 3), I("garlic", 2), I("axe", 2), I("cross", 2) },
            new() { I("bracer", 1) },
            "knife", "king-bible", "garlic");
        Run("Slots: Antonio, 5 weapons incl. Peachone (last weapon slot kept for Ebony Wings)", "ANTONIO",
            new() { I("whip", 3), I("peachone", 2), I("knife", 2), I("garlic", 2), I("axe", 2) }, new() { I("hollow-heart", 1) },
            "ebony-wings", "lightning-ring", "king-bible", "whip");
        Run("Slots: Antonio, 5 weapons, no union (last weapon slot)", "ANTONIO",
            new() { I("whip", 3), I("knife", 2), I("garlic", 2), I("axe", 2), I("cross", 2) }, new() { I("hollow-heart", 1) },
            "lightning-ring", "king-bible", "runetracer", "knife");
        Run("Slots: Antonio, Whip, 5 items incl. Hollow Heart (last item slot)", "ANTONIO", new() { I("whip", 4) },
            new() { I("hollow-heart", 1), I("armor", 1), I("wings", 1), I("clover", 1), I("crown", 1) },
            "attractorb", "spinach", "duplicator", "armor");
        Run("Slots: Antonio, Whip, 4 items (2 slots left: upgrade +0.5)", "ANTONIO", new() { I("whip", 4) },
            new() { I("hollow-heart", 1), I("armor", 1), I("wings", 1), I("clover", 1) },
            "armor", "clover", "attractorb");
        Run("Slots: Antonio, Whip + Vento Sacro (Bloody Tear grows from the Whip, no slot kept)", "ANTONIO",
            new() { I("whip", 3), I("vento-sacro", 2), I("garlic", 2), I("axe", 2), I("cross", 2) }, new() { I("hollow-heart", 1) },
            "lightning-ring", "king-bible");
        Run("Slots: Antonio, Vento Sacro without Whip (last weapon slot kept for the Whip)", "ANTONIO",
            new() { I("vento-sacro", 2), I("knife", 2), I("garlic", 2), I("axe", 2), I("cross", 2) }, new() { I("hollow-heart", 1) },
            "whip", "lightning-ring");
        Run("Slots: Antonio, Kaiser Knuckle + Bracelet (Tri-Bracelet in two steps, no slot kept)", "ANTONIO",
            new() { I("kaiser-knuckle", 2), I("bracelet", 2), I("garlic", 2), I("axe", 2), I("cross", 2) }, new() { I("hollow-heart", 1) },
            "lightning-ring", "king-bible");
        // The character's own bonus (src/data/character-profiles.json).
        Run("Profile: Gennaro, +1 projectile (weapons with Amount fit)", "GENNARO", new() { I("knife", 2) }, new() { I("bracer", 1) },
            "garlic", "axe", "laurel");
        Run("Profile: Dommario, +Duration and Speed, -Move Speed", "DOMMARIO", new() { I("king-bible", 2) }, new() { I("spellbinder", 1) },
            "runetracer", "santa-water", "lightning-ring", "wings");
        Run("Profile: Space Dude, Empty Tome feeds his ability", "SPACEDUDE", new() { I("phas3r", 2) }, new() { I("duplicator", 1) },
            "empty-tome", "spinach", "armor");
        Run("Profile: Poe, -30 Max Health", "CAMILLO", new() { I("garlic", 2) }, new() { I("pummarola", 1) },
            "hollow-heart", "armor", "crown");
        Run("Profile: Ghost Lino can't be damaged", "C1_GHOST", new() { I("lifesign-scan", 2) }, new() { I("mini-ghost", 1) },
            "armor", "hollow-heart", "spinach");
        Run("Profile: Zephyr, adept with knives", "TP_ZEPHYR", new() { I("knife", 2) }, new() { I("bracer", 1) },
            "curved-knife", "pocket-knife", "axe");
        Run("Profile: Boon Marrabbio, -110% Speed", "NEO", new() { I("thousand-edge", 1) }, new() { I("hollow-heart", 1) },
            "axe", "garlic");
        Run("Recommended evolution: Hugh, Knife for Thousand Edge", "TP_HUGH", new() { I("valmanway", 2) }, new() { I("armor", 1) },
            "knife", "axe");
        Run("Recommended evolution: Morris, Bracelet for Tri-Bracelet", "TP_MORRIS", new() { I("kaiser-knuckle", 2) }, new() { I("armor", 1) },
            "bracelet", "axe");
        // Unions of three weapons and evolutions that need another evolution first.
        Run("Union of three: Spellstring, room for both partners", "ANTONIO", new() { I("whip", 2), I("spellstring", 2) }, new() { I("armor", 1) },
            "spellstream", "spellstrike", "axe");
        Run("Union of three: Spellstring, one weapon slot left", "ANTONIO",
            new() { I("whip", 2), I("spellstring", 2), I("garlic", 2), I("king-bible", 2), I("magic-wand", 2) }, new() { I("armor", 1) },
            "spellstream", "axe");
        Run("Union of three: new Spellstring, two weapon slots left", "ANTONIO",
            new() { I("whip", 2), I("garlic", 2), I("king-bible", 2), I("magic-wand", 2) }, new() { I("armor", 1) },
            "spellstring", "axe");
        Run("Second evolution: Knife -> Thousand Edge, then Million Cut with Valmanway", "ANTONIO", new() { I("knife", 3) }, new() { I("bracer", 1) },
            "valmanway", "axe");
        Run("Second evolution: Silver Wind -> Festive Winds, then Argent Flow with Torrona's Box", "ANTONIO", new() { I("silver-wind", 3) },
            new() { I("pummarola", 1) }, "torrona-s-box", "armor");
        Run("Evolved partner: Dommario, Vento Sacro needs Bloody Tear (Whip + Hollow Heart)", "DOMMARIO", new() { I("vento-sacro", 2) }, new() { I("armor", 1) },
            "whip", "hollow-heart", "axe");
        Run("Evolved partner: Blackmore, Spirit of Light needs Holy Wand (Magic Wand + Empty Tome)", "TP_BLACKMORE",
            new() { I("summon-spirit", 2) }, new() { I("armor", 1) }, "magic-wand", "empty-tome", "axe");
        // Content from a DLC that isn't installed: Million Cut needs Valmanway (Ode to Castlevania).
        ShowRows = true;
        List<ItemSnapshot> edge() => new() { I("thousand-edge", 1), I("whip", 2), I("garlic", 2), I("axe", 2), I("cross", 2) };
        Run("DLC installed: last weapon slot kept for Valmanway (Million Cut)", "ANTONIO", edge(), new() { I("hollow-heart", 1) },
            "lightning-ring", "king-bible");
        InGame = g => g != G("valmanway");
        Run("DLC missing: no Valmanway in the game, Thousand Edge stays as it is", "ANTONIO", edge(), new() { I("hollow-heart", 1) },
            "lightning-ring", "king-bible");
        InGame = null;
        // Co-op with shared items: P2's Hollow Heart counts for P1's Whip.
        Partner = new PlayerSnapshot { Index = 1, Character = "IMELDA", Weapons = new() { I("magic-wand", 2) }, Passives = new() { I("hollow-heart", 2) } };
        Run("Co-op: P2's Hollow Heart counts for P1's Whip", "ANTONIO", new() { I("whip", 3) }, new() { I("armor", 1) },
            "hollow-heart", "empty-tome", "axe");
        Partner = null;
        // Only your own character, also as player 2 online; the teammate's item still counts.
        var team = new RunSnapshot { InRun = true };
        team.Players.Add(new PlayerSnapshot { Index = 0, Character = "ANTONIO", Weapons = new() { I("whip", 3) }, Passives = new() { I("empty-tome", 1) } });
        team.Players.Add(new PlayerSnapshot { Index = 1, Own = true, Character = "IMELDA", Weapons = new() { I("magic-wand", 8) } });
        team.Players[0].Offers.Add(G("hollow-heart"));
        team.Players[1].Offers.Add(G("axe"));
        foreach (bool onlyOwn in new[] { true, false })
        {
            Console.WriteLine($"--- Co-op as player 2, teammates {(onlyOwn ? "hidden" : "shown")}");
            foreach (var panel in Plugin.Advisor.Build(team, true, null, onlyOwn))
                Console.WriteLine($"  {panel.Title}: {string.Join(", ", panel.Rows.Select(r => $"{r.Weapon.Name} {r.StatusText} [{string.Join(" ", r.Parts.Select(x => x.Name + (x.From != null ? " from " + x.From : "")))}]"))}; offers {string.Join(", ", panel.Offers.Select(o => o.Item.Name))}");
        }
        ShowRows = false;
        Run("Your example: Alucard with Bracer, Duplicator, Empty Tome", "TP_ALUCARD", new() { I("alucart-sworb", 3) },
            new() { I("bracer", 1), I("duplicator", 1), I("empty-tome", 1) },
            "knife", "king-bible", "whip", "garlic", "santa-water", "runetracer");
        Run("Few items: Antonio with Whip only", "ANTONIO", new() { I("whip", 2) }, new(),
            "king-bible", "garlic", "santa-water", "lightning-ring", "knife", "fire-wand");
        Run("Few items: Antonio with Whip only, items offered", "ANTONIO", new() { I("whip", 2) }, new(),
            "spellbinder", "bracer", "candelabrador", "wings");
        Run("Babi-Onna: Empty Tome is to be avoided", "ONNA", new() { I("mirage-robe", 2) }, new(),
            "empty-tome", "wings", "lifesign-scan", "spinach");
        Run("Congregation: Tirajisu now recommended", "CONGREGATION", new() { I("screams-from-the-void", 1) }, new(),
            "tirajisu", "empty-tome");
        Run("Congregation, start: Screams from the Void L1", "CONGREGATION", new() { I("screams-from-the-void", 1) }, new(),
            "empty-tome", "candelabrador", "bracer", "crown", "armor", "wings");
        Run("Congregation, start: other choices", "CONGREGATION", new() { I("screams-from-the-void", 1) }, new(),
            "attractorb", "spinach", "duplicator", "garlic", "magic-wand");
        Run("Congregation later: + Garlic, Candelabrador", "CONGREGATION", new() { I("screams-from-the-void", 3), I("garlic", 2) }, new() { I("candelabrador", 1) },
            "candelabrador", "santa-water", "spellbinder", "pummarola");
        Run("Antonio, Whip + Knife", "ANTONIO", new() { I("whip", 3), I("knife", 2) }, new(),
            "duplicator", "candelabrador", "spinach", "empty-tome", "clock-lancet");
        Run("Alucard (DLC), Alucart Sworb + Knife, Duplicator", "TP_ALUCARD", new() { I("alucart-sworb", 2), I("knife", 2) }, new() { I("duplicator", 1) },
            "king-bible", "garlic", "spellbinder", "axe", "magic-wand", "armor");
        Run("Evolved Bloody Tear owned: inherits Whip stats", "ANTONIO", new() { I("bloody-tear", 1) }, new(),
            "candelabrador", "wings");
        Run("Inherited stats: Bloody Tear uses Candelabrador (same grade as community, stats come first)", "TP_ALUCARD", new() { I("bloody-tear", 1) }, new() { I("candelabrador", 2) },
            "bloody-tear");
        Run("Red Death: recommended items, the Axe can't evolve", "NOSTRO", new() { I("death-spiral", 1) }, new(),
            "axe", "dark-rift", "duplicator", "empty-tome", "candelabrador", "armor");
        Run("Death: no pairing with an evolution you already have", "TP_DEATH", new() { I("death-spiral", 1) }, new() { I("candelabrador", 1) },
            "axe", "dark-rift");
        Steps("Red Death, start", "NOSTRO", new() { I("death-spiral", 1) }, new());
        InGame = id => !id.StartsWith("TP_");
        Steps("Red Death, start, without Ode to Castlevania", "NOSTRO", new() { I("death-spiral", 1) }, new());
        InGame = null;
        Steps("Red Death with Dark Rift, Duplicator, Empty Tome", "NOSTRO", new() { I("death-spiral", 1), I("dark-rift", 3) },
            new() { I("duplicator", 1), I("empty-tome", 2) });
        Steps("Antonio, start", "ANTONIO", new() { I("whip", 1) }, new());
        Steps("Antonio, Bloody Tear ready", "ANTONIO", new() { I("whip", 8) }, new() { I("hollow-heart", 1) });
        Steps("no recommendations: Exdash, start", "EXDASH", new() { I("ebony-wings", 1) }, new());
        Steps("all slots full: only levels", "ANTONIO",
            new() { I("whip", 8), I("knife", 2), I("garlic", 2), I("axe", 2), I("cross", 2), I("king-bible", 2) },
            new() { I("armor", 1), I("wings", 1), I("clover", 1), I("crown", 1), I("attractorb", 1), I("bracer", 1) });
        // Second and third evolutions and their slots.
        Run("Vento Sacro, one item slot: Fuwalafuwaloo needs Hollow Heart for its Bloody Tear", "ANTONIO",
            new() { I("vento-sacro", 3), I("whip", 3) }, new() { I("spinach", 1), I("armor", 1), I("wings", 1), I("clover", 1), I("crown", 1) },
            "hollow-heart", "candelabrador", "whip");
        Run("Knife with Bracer, last weapon slot: Valmanway for Million Cut later", "ANTONIO",
            new() { I("knife", 3), I("garlic", 2), I("axe", 2), I("cross", 2), I("king-bible", 2) }, new() { I("bracer", 1) },
            "lightning-ring", "valmanway", "knife");
        Run("the same, but Peachone + Ebony Wings will free a slot: room for Icebrand (King Bible) too", "ANTONIO",
            new() { I("knife", 3), I("peachone", 2), I("ebony-wings", 2), I("king-bible", 2), I("garlic", 2) }, new() { I("bracer", 1) },
            "lightning-ring", "valmanway");
        Run("Bracelet: Kaiser Knuckle is for the third evolution", "ANTONIO", new() { I("bracelet", 2) }, new(),
            "kaiser-knuckle", "garlic");
        Run("Silver Wind with the item for its second evolution, and without", "ANTONIO", new() { I("whip", 2) }, new() { I("torrona-s-box", 1) },
            "silver-wind", "knife");
        Run("Silver Wind without", "ANTONIO", new() { I("whip", 2) }, new(), "silver-wind", "knife");
        // What level-ups can't offer: explained, not suggested, and no slots kept free for it.
        Func<string, PoolState> Without(params string[] ids) => id => ids.Select(G).Contains(id) ? PoolState.Missing : PoolState.Available;
        Steps("Red Death, Dark Rift locked", "NOSTRO", new() { I("death-spiral", 1) }, new(), Without("dark-rift"));
        Steps("Red Death, everything unlocked", "NOSTRO", new() { I("death-spiral", 1) }, new(), Without());
        Steps("Red Death, Dark Rift banished", "NOSTRO", new() { I("death-spiral", 1) }, new(),
            id => id == G("dark-rift") ? PoolState.Banished : PoolState.Available);
        Steps("Red Death, pool not readable", "NOSTRO", new() { I("death-spiral", 1) }, new(), _ => PoolState.Unknown);
        Steps("King Bible and Death Spiral, Icebrand and Dark Rift locked: the same way, one line", "NOSTRO",
            new() { I("death-spiral", 1), I("king-bible", 2) }, new(), Without("dark-rift", "icebrand"));
        Steps("Knife, last weapon slot, Valmanway and Bracer locked", "ANTONIO",
            new() { I("knife", 3), I("garlic", 2), I("axe", 2), I("cross", 2), I("king-bible", 2) }, new(), Without("valmanway", "bracer"));
        // The way over all steps in words.
        Chain("Whip, start", "ANTONIO", new() { I("whip", 3) }, new());
        Chain("Whip and Hollow Heart ready, Vento Sacro in hand", "ANTONIO", new() { I("whip", 8), I("vento-sacro", 2) }, new() { I("hollow-heart", 1) });
        Chain("Bracelet: three steps", "ANTONIO", new() { I("bracelet", 2) }, new());
        Chain("Red Death, Dark Rift locked", "NOSTRO", new() { I("death-spiral", 1), I("king-bible", 2) }, new(), Without("dark-rift", "icebrand"));
        Chain("Clock Lancet: rings lie in the stage", "ANTONIO", new() { I("clock-lancet", 7) }, new() { I("gold-ring", 3) }, Without("silver-ring"));
        Steps("Clock Lancet: rings are explained, not locked", "ANTONIO", new() { I("clock-lancet", 7) }, new(), Without("silver-ring", "gold-ring"));
        Chain("Cannone Ladonna, start", "CANNONE", new() { I("garneton", 1) }, new() { I("amimic-apollo", 1) });
        Run("Cannone Ladonna, start", "CANNONE", new() { I("garneton", 2) }, new() { I("amimic-apollo", 1) }, "spinach", "duplicator", "garlic", "garneton");
        Chain("Real Trio: relic and level", "EX_SEFIROTTO", new() { I("vergamena", 4) }, new());
        Chain("Amberborne", "AMBERBORNE", new() { I("mart-hello", 8) }, new() { I("parm-aegis", 1) });
        // What the save says: unlocked, sealed, and one that can't be right.
        LevelUpPool.Unlocked save = LevelUpPool.Parse("x{\"UnlockedWeapons\":[\"WHIP\",\"GARLIC\"],\"SealedWeapons\":[\"GARLIC\"]}");
        Console.WriteLine($"--- Save: WHIP {LevelUpPool.StateOf(save, "WHIP")}, GARLIC {LevelUpPool.StateOf(save, "GARLIC")}, TP_DARKRIFT {LevelUpPool.StateOf(save, "TP_DARKRIFT")}; " +
            $"without start weapons {(LevelUpPool.Parse("{\"UnlockedWeapons\":[]}") == null ? "unknown" : "read")}");
        // Every character has next steps, also without recommendations; none is an evolved weapon
        // to pick up, and no list is longer than the overlay shows.
        int without = 0, evolvedSteps = 0, tooLong = 0;
        foreach (string character in Data.Characters.Keys)
        {
            var snap = new RunSnapshot { InRun = true };
            snap.Players.Add(new PlayerSnapshot { Index = 0, Character = character, Weapons = new() { I("whip", 3) }, Passives = new() });
            var steps = Plugin.Advisor.Build(snap, true)[0].Steps;
            if (steps.Count == 0) without++;
            if (steps.Count > 3) tooLong++;
            evolvedSteps += steps.Count(s => Data.Evolutions.Any(e => e.Result == s.Item.Id));
        }
        Console.WriteLine($"--- Next up for every character: {without} without steps, {tooLong} too long, {evolvedSteps} evolved weapons");
        // Every character once, whatever its profile, recommendations and advice: no exceptions.
        int graded = 0;
        foreach (string character in Data.Characters.Keys)
        {
            var snap = new RunSnapshot { InRun = true };
            var p = new PlayerSnapshot { Index = 0, Character = character, Weapons = new() { I("whip", 3), I("knife", 1) }, Passives = new() { I("armor", 1) } };
            p.Offers.AddRange(new[] { "whip", "magic-wand", "garlic", "hollow-heart", "empty-tome", "spinach" }.Select(G));
            snap.Players.Add(p);
            graded += Plugin.Advisor.Build(snap, true)[0].Offers.Count(o => o.Grade != "?");
        }
        Console.WriteLine($"--- Every character ({Data.Characters.Count} game IDs): {graded} choices graded");
        Plugin.Advisor = new EvolutionAdvisor(Data, "de");
        Run("German", "TP_ALUCARD", new() { I("knife", 2), I("garlic", 2) }, new() { I("candelabrador", 1) },
            "whip", "duplicator", "axe");
        Steps("German: Red Death, start", "NOSTRO", new() { I("death-spiral", 1) }, new());
        Steps("German: Red Death, Dark Rift locked", "NOSTRO", new() { I("death-spiral", 1) }, new(), Without("dark-rift", "duplicator"));
        Chain("German: Red Death", "NOSTRO", new() { I("death-spiral", 1), I("whip", 5), I("clock-lancet", 7) }, new() { I("gold-ring", 3) }, Without("dark-rift"));
        Steps("German: Antonio, Bloody Tear ready", "ANTONIO", new() { I("whip", 8) }, new() { I("hollow-heart", 1) });
    }
}
