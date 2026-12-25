using Driftwall.Core;
using Windows.Storage;
using Windows.System.UserProfile;

namespace Driftwall.Wallpaper;

internal static class LockScreenSync
{
    // A policy or a Windows edition can deny personalisation independently of the desktop.
    public static async Task ApplyAsync(string path)
    {
        try
        {
            // TrySetLockScreenImageAsync can return false in an unpackaged WPF process.
            // SetImageFileAsync works in the user's interactive desktop and reports errors.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var file = await StorageFile.GetFileFromPathAsync(path).AsTask(timeout.Token);
            await LockScreen.SetImageFileAsync(file).AsTask(timeout.Token);
            Log.Info("Lock screen updated from " + Path.GetFileName(path));
        }
        catch (Exception ex) { Log.Warn("Could not update the lock screen.", ex); }
    }
}
