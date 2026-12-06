// The update check's parts that work without the network: reading the version from the project
// file and comparing versions. With "live", it also asks GitHub.
using System;
using VSCheatsheetBridge;

public static class UpdateTest
{
    public static void Run(bool live)
    {
        Plugin.Logger = new BepInEx.Logging.ManualLogSource();
        Console.WriteLine("parse: " + UpdateCheck.ParseVersion("<PropertyGroup>\n    <Version>0.11.0</Version>\n</PropertyGroup>"));
        Console.WriteLine("parse without version: " + (UpdateCheck.ParseVersion("<Project/>") ?? "null"));
        foreach (var (a, b) in new[] { ("0.11.0", "0.10.0"), ("0.10.0", "0.10.0"), ("0.9.9", "0.10.0"), ("1", "0.12.3"), ("x", "0.1.0") })
            Console.WriteLine($"{a} newer than {b}: {UpdateCheck.IsNewer(a, b)}");
        if (!live) return;
        UpdateCheck.Start("0.1.0");
        for (int i = 0; i < 100 && !UpdateCheck.TakeNews(out string news); i++)
        {
            System.Threading.Thread.Sleep(200);
            if (i == 99) Console.WriteLine("no answer");
        }
        Console.WriteLine($"live: newer version {UpdateCheck.NewerVersion ?? "none"}");
    }
}
