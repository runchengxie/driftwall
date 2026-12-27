# Driftwall fork

This fork owns the Windows wallpaper engine and the signed-in user's daily rotation.
Keep changes on this fork unless the owner explicitly requests an upstream contribution.

- The WPF app lives in `src/Driftwall`. Both UI and one-shot rotation use
  `Wallpaper/WallpaperEngine.cs`. Keep lock screen updates opt-in, after a successful
  desktop change. The Windows sign-in background preference belongs to the user.
- On Windows with the .NET 10 SDK, run `./build.ps1 -Installer` in PowerShell to
  build the executable and installer. Run `dotnet run --project tools/SelfTest -c Release -- --webb`
  for offline provider tests. Run `dotnet run --project tools/SelfTest -c Release`
  on a disposable Windows desktop to test composition and wallpaper handoff.
  This test temporarily changes desktop wallpaper. Review the test log even when CI is green.
- Keep photos, logs, settings, API keys and build artifacts out of Git. Deploy only
  verified builds to a stable install location. Do not publish releases or alter a
  user's schedule without authorization.
- GitHub Pages serves main's `docs/` directory. Keep English and zh-CN guides,
  both site entry points and the copy of LICENSE aligned. Run
  `./tools/check-docs.ps1` and `node --check docs/sky.js` from the repository root.
  Inspect the Windows CI dependency report and desktop test skips.
