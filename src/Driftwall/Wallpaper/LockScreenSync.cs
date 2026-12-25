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
                var file = await StorageFile.GetFileFromPathAsync(path);
                if (await UserProfilePersonalizationSettings.Current.TrySetLockScreenImageAsync(file))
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
