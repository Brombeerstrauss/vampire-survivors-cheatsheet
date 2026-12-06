// The F7 menu without a mouse: tap and hold on one key, and stepping through the buttons.
using System;
using System.Collections.Generic;
using VSCheatsheetBridge;

public static class MenuKeyTest
{
    public static void Run()
    {
        var key = new TapHold(500);
        var log = new List<string>();
        // (time in ms, key down?, menu open?)
        var steps = new[] {
            (0, true, false), (100, true, false), (150, false, false),   // tap with the menu closed
            (1000, true, true), (1200, false, true),                     // tap: next button
            (2000, true, true), (2400, true, true), (2550, true, true), (2900, true, true), (3000, false, true), // hold: one press, release is no tap
            (4000, true, false), (4700, true, false), (4800, false, false), // long press with the menu closed: a tap (opens it)
        };
        foreach (var (t, down, open) in steps)
        {
            TapHold.Action a = key.Step(down, t, holdAllowed: open);
            if (a != TapHold.Action.None) log.Add($"{t}:{a}");
        }
        Console.WriteLine("tap/hold: " + string.Join(", ", log));

        var map = new MinimapOverlay();
        map.SelectFirst();
        var seen = new List<int> { map.Selected };
        for (int i = 0; i < 12; i++) { map.SelectNext(); seen.Add(map.Selected); }
        Console.WriteLine("buttons in turn: " + string.Join(" ", seen));
        var label = typeof(MinimapOverlay).GetMethod("ButtonLabel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        object[] args = { MinimapOverlay.Close, false };
        Console.WriteLine($"last button: {label.Invoke(null, args)}");
    }
}
