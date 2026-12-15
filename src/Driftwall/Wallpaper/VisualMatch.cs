using System.Numerics;
using System.Windows.Media.Imaging;

namespace Driftwall.Wallpaper;

// Compare a whole image with the other image's whole frame and common crop windows.
// Never compare two small patches: a shared patch of black sky is not a match.
internal static class VisualMatch
{
    public static ulong[] Fingerprint(BitmapSource source)
    {
        const int n = 48;
        var gray = DesktopLayout.Sample(source, n);
        if (gray.Max() - gray.Min() < 16) return [];
        var result = new List<ulong>();
        void Add(int left, int top, int w, int h)
        {
            // Average cells before comparing gradients to suppress individual stars and JPEG noise.
            Span<int> grid = stackalloc int[81];
            for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
            {
                int sum = 0, count = 0;
                for (int j = y * h / 9; j < (y + 1) * h / 9; j++)
                for (int i = x * w / 9; i < (x + 1) * w / 9; i++)
                {
                    sum += gray[(top + j) * n + left + i];
                    count++;
                }
                grid[y * 9 + x] = sum * 16 / count;
            }
            ulong horizontal = 0, vertical = 0;
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int i = y * 9 + x;
                ulong bit = 1UL << (8 * y + x);
                if (grid[i + 1] > grid[i]) horizontal |= bit;
                if (grid[i + 9] > grid[i]) vertical |= bit;
            }
            result.Add(horizontal);
            result.Add(vertical);
        }
        Add(0, 0, n, n);
        foreach (int trim in new[] { 6, 12, 18 })
        {
            foreach (int x in new[] { 0, trim / 2, trim })
            {
                Add(x, 0, n - trim, n);
                Add(0, x, n, n - trim);
                foreach (int y in new[] { 0, trim / 2, trim }) Add(x, y, n - trim, n - trim);
            }
        }
        return result.ToArray();
    }

    public static bool Similar(ulong[]? a, ulong[]? b) =>
        a is { Length: >= 2 } && b is { Length: >= 2 } && (Matches(a, b) || Matches(b, a));

    private static bool Matches(ulong[] whole, ulong[] windows)
    {
        int ones = BitOperations.PopCount(whole[0]) + BitOperations.PopCount(whole[1]);
        if (ones < 16 || ones > 112) return false;
        for (int i = 0; i + 1 < windows.Length; i += 2)
        {
            int distance = BitOperations.PopCount(whole[0] ^ windows[i])
                         + BitOperations.PopCount(whole[1] ^ windows[i + 1]);
            if (distance <= 10) return true;
        }
        return false;
    }
}
