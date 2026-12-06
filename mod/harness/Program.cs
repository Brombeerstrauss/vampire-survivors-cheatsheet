// Tests the plugin's logic without the game: dotnet run -- minimap | grading | stagemap | update [live] | menukey
public static class Program
{
    public static int Main(string[] args)
    {
        // Same output on every PC (decimal points), so it can be compared with expected/<test>.txt.
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string test = args.Length > 0 ? args[0] : "";
        switch (test)
        {
            case "minimap": MinimapTest.Run(); return 0;
            case "grading": GradingTest.Run(); return 0;
            case "stagemap": StageMapTest.Run(); return 0;
            case "update": UpdateTest.Run(args.Length > 1 && args[1] == "live"); return 0;
            case "menukey": MenuKeyTest.Run(); return 0;
            default:
                System.Console.WriteLine("Usage: dotnet run -- minimap | grading | stagemap | update [live] | menukey");
                return 1;
        }
    }
}
