using Microsoft.Win32;

/// <summary>
/// Start with Windows through the current-user Run value, the one registration that both Settings
/// and setup's "Start with Windows" task manage. Setup up to 1.8.6 used a Startup-folder shortcut
/// instead: such a shortcut still counts as enabled, and any change of the setting removes it so the
/// Run value is left as the only registration.
/// </summary>
internal sealed class StartupManager
{
    internal const string DefaultRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "ClippedImageToPath";

    /// <summary>Shortcut names older setups and portable copies placed in the Startup folder.</summary>
    internal static readonly string[] LegacyShortcutNames = ["Clipped Image to Path.lnk", "ClippedImageToPath.lnk"];

    private readonly string _runKeyPath;
    private readonly string _startupFolder;
    private readonly Action<string> _log;

    internal StartupManager(Action<string> log)
        : this(DefaultRunKeyPath, Environment.GetFolderPath(Environment.SpecialFolder.Startup), log)
    {
    }

    /// <summary>Test seam: a scratch registry key and folder instead of the real ones.</summary>
    internal StartupManager(string runKeyPath, string startupFolder, Action<string> log)
    {
        _runKeyPath = runKeyPath;
        _startupFolder = startupFolder;
        _log = log;
    }

    internal bool IsEnabled => HasRunValue() || LegacyShortcuts().Any();

    /// <summary>Registers or removes autostart for <paramref name="exePath"/>. Returns the error, or null.</summary>
    internal string? SetEnabled(bool enabled, string? exePath)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(_runKeyPath, writable: true);
            if (enabled)
            {
                if (string.IsNullOrEmpty(exePath)) return "The executable path is unknown.";
                key.SetValue(ValueName, $"\"{exePath}\"", RegistryValueKind.String);
                _log($"registered for startup: {exePath}");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                _log("removed the startup registration");
            }

            // Either way the Run value is now the only registration: a leftover shortcut would start
            // the app although autostart is off, or a second time when it is on.
            foreach (var shortcut in LegacyShortcuts().ToList())
            {
                File.Delete(shortcut);
                _log($"removed the startup shortcut {shortcut}");
            }

            return null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            _log($"startup registration failed: {ex.Message}");
            return ex.Message;
        }
    }

    private bool HasRunValue()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(_runKeyPath, writable: false);
            return key?.GetValue(ValueName) is string value && value.Length > 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            _log($"could not read the startup registration: {ex.Message}");
            return false;
        }
    }

    private IEnumerable<string> LegacyShortcuts()
    {
        if (string.IsNullOrEmpty(_startupFolder)) yield break;
        foreach (var name in LegacyShortcutNames)
        {
            var path = Path.Combine(_startupFolder, name);
            if (File.Exists(path)) yield return path;
        }
    }
}
