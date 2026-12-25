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
            if (UserProfilePersonalizationSettings.IsSupported())
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                var file = await StorageFile.GetFileFromPathAsync(path).AsTask(timeout.Token);
                if (await UserProfilePersonalizationSettings.Current.TrySetLockScreenImageAsync(file).AsTask(timeout.Token))
                {
                    Log.Info("Lock screen updated from " + Path.GetFileName(path));
                    return;
                }
            }
            Log.Warn("Windows declined the lock screen update.");
        }
        catch (Exception ex) { Log.Warn("Could not update the lock screen.", ex); }
    }
}
