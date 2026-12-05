using System.Diagnostics;
using System.Text;

namespace Novolis.IO.Mobile.Android;

/// <summary>Locates a real <c>adb</c> executable used to host the ADB server daemon.</summary>
public static class AdbLocator
{
    /// <summary>
    /// Resolves <c>adb</c> under <c>ANDROID_HOME</c> / <c>ANDROID_SDK_ROOT</c>, common SDK paths, then PATH.
    /// Always verifies the file exists.
    /// </summary>
    public static string Resolve(string? adbPath = null)
    {
        if (!string.IsNullOrWhiteSpace(adbPath))
        {
            var full = Path.GetFullPath(adbPath);
            if (!File.Exists(full))
                throw new FileNotFoundException($"adb executable not found: {full}", full);
            return full;
        }

        foreach (var root in SdkRoots())
        {
            var candidate = Path.Combine(root, "platform-tools", FileName);
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        var onPath = FindOnPath(FileName);
        if (onPath is not null)
            return onPath;

        throw new FileNotFoundException(
            "adb not found. Set ANDROID_HOME (or ANDROID_SDK_ROOT) to an SDK with platform-tools, or put adb on PATH.",
            FileName);
    }

    /// <summary>Executable file name for the current OS.</summary>
    public static string FileName => OperatingSystem.IsWindows() ? "adb.exe" : "adb";

    private static IEnumerable<string> SdkRoots()
    {
        foreach (var key in new[] { "ANDROID_HOME", "ANDROID_SDK_ROOT" })
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (!string.IsNullOrWhiteSpace(value))
                yield return value;
        }

        if (OperatingSystem.IsWindows())
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            yield return Path.Combine(local, "Android", "Sdk");
        }
        else if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            yield return Path.Combine(home, "Library", "Android", "sdk");
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            yield return Path.Combine(home, "Android", "Sdk");
        }
    }

    private static string? FindOnPath(string fileName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
            return null;

        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), fileName);
                if (File.Exists(candidate))
                    return Path.GetFullPath(candidate);
            }
            catch
            {
                // ignore malformed PATH segments
            }
        }

        return null;
    }
}
