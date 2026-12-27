using Driftwall.Sources;
using Driftwall.Wallpaper;

namespace Driftwall.Core;

/// <summary>Task Scheduler entry point. A manual change is independent of the app's interval timer.</summary>
internal static class OneShot
{
    public const string Switch = "--rotate-once";
    public static bool Requested(string[] args) => args is [Switch];

    public static async Task<bool> RunAsync()
    {
        using var settings = new SettingsStore();
        using var collections = new CollectionsStore();
        var cache = new ImageCache(Net.Client)
        {
            MaxBytes = settings.Settings.CacheSizeMegabytes * 1024L * 1024L,
            PreferWebbJpeg = settings.Settings.PreferWebbJpeg
        };
        var engine = new WallpaperEngine(cache);
        using var rotation = new RotationService(settings, new SourceRegistry(collections), cache, engine,
            oneShot: true);
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        Log.Info("One-shot wallpaper change requested.");
        bool changed = await ChangeAndSweepAsync(() => rotation.NextAsync(deadline.Token), cache.SweepAll);
        Log.Info(changed ? "One-shot wallpaper change completed." : "No wallpaper applied.");
        return changed;
    }

    // Small daily downloads never reach the in-process sweep threshold. Finish eviction
    // before exiting or acknowledging the request, even when rotation fails.
    internal static async Task<bool> ChangeAndSweepAsync(Func<Task<bool>> change, Action sweep)
    {
        try { return await change(); }
        finally
        {
            try { await Task.Run(sweep); }
            catch (Exception ex) { Log.Warn("Scheduled cache cleanup failed.", ex); }
        }
    }

    // The UI owns the cache and rotation history when it is open. Ask it to make the
    // change and wait for its result so Task Scheduler sees a real failure on timeout.
    private static string EventName(Guid id, bool success) => $@"Local\Driftwall.Rotate.{id:N}.{success}";

    public static async Task<bool> RelayAsync(SingleInstance instance, string argsFile)
    {
        var id = Guid.NewGuid();
        using var done = new EventWaitHandle(false, EventResetMode.AutoReset, EventName(id, true));
        using var failed = new EventWaitHandle(false, EventResetMode.AutoReset, EventName(id, false));
        File.WriteAllLines(argsFile, [Switch, id.ToString("N")]);
        instance.SignalFirstInstance();
        return await Task.Run(() => WaitHandle.WaitAny([done, failed], TimeSpan.FromMinutes(5)) == 0);
    }

    public static async Task ReplyAsync(Guid id, Func<Task<bool>> change)
    {
        try
        {
            using var done = EventWaitHandle.OpenExisting(EventName(id, true));
            using var failed = EventWaitHandle.OpenExisting(EventName(id, false));
            bool ok = false;
            try { ok = await change(); }
            finally { (ok ? done : failed).Set(); }
        }
        catch (Exception ex) { Log.Error("Could not complete a scheduled request.", ex); }
    }
}
