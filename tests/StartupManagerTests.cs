using Microsoft.Win32;

/// <summary>Start with Windows on a scratch HKCU key and temp folder, never the real Run key or Startup folder.</summary>
static class StartupManagerTests
{
    private const string Root = @"Software\ClippedImageToPath.Tests";

    internal static void Run()
    {
        var shortcutName = StartupManager.LegacyShortcutNames[0];

        Scenario("nothing registered is off", (manager, _, _) => !manager.IsEnabled);

        Scenario("a Startup shortcut from older setups counts as on", (manager, folder, _) =>
        {
            File.WriteAllText(Path.Combine(folder, shortcutName), "");
            return manager.IsEnabled;
        });

        Scenario("turning on writes the quoted Run value and replaces the shortcut", (manager, folder, key) =>
        {
            File.WriteAllText(Path.Combine(folder, shortcutName), "");
            var error = manager.SetEnabled(true, @"C:\Apps\ClippedImageToPath.exe");
            using var run = Registry.CurrentUser.OpenSubKey(key);
            return error is null && manager.IsEnabled && Directory.GetFiles(folder).Length == 0
                && (string?)run?.GetValue(StartupManager.ValueName) == "\"C:\\Apps\\ClippedImageToPath.exe\"";
        });

        Scenario("turning off removes the Run value and every legacy shortcut", (manager, folder, key) =>
        {
            manager.SetEnabled(true, @"C:\Apps\ClippedImageToPath.exe");
            foreach (var name in StartupManager.LegacyShortcutNames) File.WriteAllText(Path.Combine(folder, name), "");
            var error = manager.SetEnabled(false, null);
            using var run = Registry.CurrentUser.OpenSubKey(key);
            return error is null && !manager.IsEnabled && Directory.GetFiles(folder).Length == 0
                && run?.GetValue(StartupManager.ValueName) is null;
        });

        Scenario("turning on without an executable path fails and changes nothing", (manager, _, _) =>
            manager.SetEnabled(true, null) is not null && !manager.IsEnabled);
    }

    private static void Scenario(string name, Func<StartupManager, string, string, bool> body)
    {
        var key = $@"{Root}\Run-{Guid.NewGuid():N}";
        var folder = Directory.CreateTempSubdirectory("clipped-startup-").FullName;
        try
        {
            if (!body(new StartupManager(key, folder, _ => { }), folder, key)) throw new Exception("Start with Windows: " + name);
            Console.WriteLine("PASS: Start with Windows: " + name);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(Root, throwOnMissingSubKey: false);
            Directory.Delete(folder, recursive: true);
        }
    }
}
