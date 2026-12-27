# Windows setup and operations

[简体中文](guide.zh-CN.md) · [Home](../README.md) · [Photo sources and framing](SOURCES.md)

## Build and start

On Windows 10 version 2004 or later, install the .NET 10 SDK. Confirm that `dotnet --list-sdks` includes 10.x. From the fork root in PowerShell run `.\build.ps1`. The default x64 output is a self-contained `dist\Driftwall.exe`. Use `-Runtime win-arm64` for ARM64 or `-FrameworkDependent` with a compatible .NET Desktop Runtime. The build may restart a running copy in the output folder.

Exit the tray app before switching builds. Copy the executable to a stable user-writable folder. Save the previous executable and back up `%LOCALAPPDATA%\Driftwall` privately before changing versions. To roll back, exit the app and restore the previous executable and matching settings. Unsigned builds can show an unknown publisher warning. Verify the source before running.

## Updates

The desktop app checks [runchengxie/driftwall](https://github.com/runchengxie/driftwall/releases) for stable releases. The **Check now** button uses the same channel. If no eligible release exists it offers nothing. It never falls back to Project Max. CI artifacts and previews are excluded. Automatic installation defaults to on. Turn off **Install updates automatically** to review offers manually. This does not disable checks. Standalone `--rotate-once` does not run the desktop updater.

Older builds can still install upstream releases. Exit them and replace the executable manually once. Both variants can display 1.0.5. Check the source named in Settings and record the commit and binary hash.

Maintainers can compare the original project without merging or changing remotes. Run these commands from a clean checkout of this fork's main branch.

```powershell
git fetch --no-tags https://github.com/projectmax-org/driftwall.git main
git log --oneline HEAD..FETCH_HEAD
```

Review useful changes on a separate branch and run the checks below before merging. Publishing requires separate approval. A stable update must be newer than the installed version. The tag `vMAJOR.MINOR.PATCH` must match the project version. The release workflow tests the tagged source and publishes `DriftwallSetup-<version>.exe`, `Driftwall.exe` and `SHA256SUMS.txt` together.

## First wallpaper

New settings start with Wallhaven and Bing and a 30-minute interval. Add **ESA/Webb HD** under Browse. Disable other sources for Webb only. Choose **Fill** and span one photo across monitors. Hover over a photo, choose **Crop**, adjust the framing, then **Save crop** and **Set**. See [quality limits](SOURCES.md#webb).

Ctrl+Right advances, Ctrl+Left goes back, F5 renders again and Esc closes to the tray.

<a id="daily"></a>
## Daily rotation

1. Turn off interval rotation and launch at sign-in for a standalone schedule. Other change triggers and Windows slideshows can also replace the image.
2. In Windows Task Scheduler, use the signed-in user's interactive session, a daily trigger and the stable executable path. Put only `--rotate-once` in the arguments field. Enable missed starts if desired.
3. Test manually only when ready to change the desktop. The command below waits for the GUI executable. A zero exit code means the desktop changed. Failure or timeout returns nonzero.

```powershell
$process = Start-Process -FilePath .\Driftwall.exe -ArgumentList '--rotate-once' -Wait -PassThru
$process.ExitCode
```

Run this example from the installation folder. The command works even with interval rotation paused. An open instance handles the request, so use the same build. The client waits up to five minutes for a reply. Standalone rotation requests cancellation after eight minutes. Disable the scheduled task to stop daily changes.

**Settings → Behaviour → Sync lock screen** is off by default. After desktop success, the primary display's rendered PNG is used, falling back to the first updated screen. A lock screen error is logged separately. Disabling sync leaves the last image visible. Anyone at the computer may see it before signing in. Windows controls the sign-in background separately.

## Disk usage and diagnosis

Exit the app before editing `%LOCALAPPDATA%\Driftwall\settings.json`. Merge keys into the existing object. Do not replace it. This example favors full-size JPEG and avoids prefetching.

```json
{
  "preferWebbJpeg": true,
  "prefetchCount": 0,
  "cacheSizeMegabytes": 1024
}
```

TIFF is preferred by default. Prefetch defaults to 2. The budget (64–65536 MiB, default 1024) applies **separately** to originals and thumbnails. Each scheduled rotation checks both directories before returning. Above budget, it attempts to remove least recently accessed files down to 80%. Active partial downloads, saved collections and rendered PNGs are outside this limit. Files in use and interrupted downloads can leave extra bytes.

Check `driftwall.log` in the same app folder and Task Scheduler history. If the desktop stays unchanged, confirm the interactive user, selected sources, available network and native image size. A successful task alone does not confirm lock screen sync.

<a id="development"></a>
## Development and checks

Under `src/Driftwall`, `Sources/SourceRegistry.cs` resolves configured providers. `Core/RotationService.cs` queues and filters photos. `Core/ImageCache.cs` downloads them. `Wallpaper/ImageComposer.cs` renders monitor-sized PNGs on the imaging path. `Wallpaper/WallpaperEngine.cs` applies them through Windows. The WPF UI, tray and scheduler share these services. `Core/OneShot.cs` also supports a separate scheduled process.

```powershell
.\build.ps1 -Installer
dotnet run --project tools/SelfTest -c Release -- --webb
.\tools\check-docs.ps1
```

The installer build fetches Inno Setup when needed and adds `dist\DriftwallSetup-<version>.exe`. CI build artifacts are separate from Releases. The offline tests use synthetic inputs. On a disposable Windows desktop also run `dotnet run --project tools/SelfTest -c Release`. This temporarily changes the wallpaper and attempts to restore it. Check the log for skips when the original desktop cannot be restored safely. Production wallpaper, real API keys and live provider availability are outside offline test coverage.

GitHub Pages serves the static files in `docs/` from main. Edit both HTML files and both versions of each guide together. The website's language links do not change the English desktop UI.
