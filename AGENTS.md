# ClippedImageToPath contributor instructions

Run `dotnet run --project tests/Updater.Tests.csproj -c Release` on Windows. Keep installer upgrades compatible with existing settings. Test shutdown through the application listener and wait for the instance mutex before replacing files.

Use the existing WPF theme and dialog components. Check keyboard navigation, light and dark themes, and scaling across monitors.
