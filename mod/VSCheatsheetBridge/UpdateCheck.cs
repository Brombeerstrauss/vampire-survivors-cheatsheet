using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VSCheatsheetBridge;

// Asks GitHub once per game start whether there is a newer version of the plugin (the <Version>
// in the project file on the main branch); if so, the overlay says so and the log names the
// download. Nothing is downloaded or installed: updating stays with you (download the project
// again and run the build script). Setting Overlay.CheckForUpdates, off by default: the request
// shows GitHub your IP address and when you play. Without it, the install scripts warn about an
// older folder, and the cheatsheet app compares the connected plugin's version with the one it
// was built with, without a request of its own.
// The request runs in the background; its result is picked up in Update (TakeNews).
internal static class UpdateCheck
{
    public const string VersionUrl =
        "https://raw.githubusercontent.com/Brombeerstrauss/vampire-survivors-cheatsheet/main/mod/VSCheatsheetBridge/VSCheatsheetBridge.csproj";
    public const string DownloadUrl = "https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/archive/refs/heads/main.zip";

    private static volatile string _newer;
    private static volatile string _news;

    /// <summary>The newer version on GitHub, or null (none, not checked yet, or the check failed).</summary>
    public static string NewerVersion => _newer;

    /// <summary>Starts the check in the background.</summary>
    public static void Start(string current)
    {
        Task.Run(async () =>
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd($"VSCheatsheetBridge/{current}");
                string latest = ParseVersion(await http.GetStringAsync(VersionUrl).ConfigureAwait(false));
                if (latest == null)
                {
                    _news = "[Update] no version number found on GitHub";
                }
                else if (IsNewer(latest, current))
                {
                    _newer = latest;
                    _news = $"[Update] VS Cheatsheet Bridge {latest} is available (you have {current}). " +
                        $"Download the project again ({DownloadUrl}) and run its build script.";
                }
                else
                {
                    _news = $"[Update] up to date ({current})";
                }
            }
            catch (Exception ex)
            {
                _news = $"[Update] could not check for a newer version: {ex.GetBaseException().Message}";
            }
        });
    }

    /// <summary>The check's result as a log line, once. Call from the main thread.</summary>
    public static bool TakeNews(out string message)
    {
        message = _news;
        if (message == null) return false;
        _news = null;
        return true;
    }

    /// <summary>The &lt;Version&gt; from a project file, or null.</summary>
    internal static string ParseVersion(string project)
    {
        Match m = Regex.Match(project ?? "", @"<Version>\s*([0-9]+(?:\.[0-9]+)*)\s*</Version>");
        return m.Success ? m.Groups[1].Value : null;
    }

    /// <summary>Is `latest` a higher version than `current` (numbers, e.g. 0.10.0 &gt; 0.9.2)?</summary>
    internal static bool IsNewer(string latest, string current) =>
        Version.TryParse(TwoParts(latest), out Version l) && Version.TryParse(TwoParts(current), out Version c) && l > c;

    // System.Version needs at least "major.minor".
    private static string TwoParts(string v) => v != null && !v.Contains('.') ? v + ".0" : v;
}
