using System;
using System.IO;

namespace DesktopPet.Avalonia;

/// <summary>
/// Best-effort error log. The app has no console and no main window to report
/// problems in, so failures are written to a small file under the user's
/// local application data folder. Logging never throws.
/// </summary>
internal static class ErrorLog
{
    private const long MaxBytes = 256 * 1024;

    private static readonly object Gate = new();
    private static string? _lastEntry;

    public static string FilePath { get; } = Path.Combine(AppDataDirectory(), "error-avalonia.log");

    /// <summary>Per-user folder for the log and other local state.</summary>
    public static string AppDataDirectory()
    {
        string root = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        return Path.Combine(string.IsNullOrEmpty(root) ? Path.GetTempPath() : root, "DesktopPet");
    }

    public static void Write(string context, Exception? exception)
    {
        try
        {
            string entry = $"{context}: {exception}";

            lock (Gate)
            {
                // The animation timer fires 20 times per second, so a repeating
                // failure is recorded only once.
                if (entry == _lastEntry)
                {
                    return;
                }

                _lastEntry = entry;
                Directory.CreateDirectory(AppDataDirectory());

                FileInfo file = new(FilePath);
                if (file.Exists && file.Length > MaxBytes)
                {
                    file.Delete();
                }

                File.AppendAllText(
                    FilePath,
                    $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} {entry}{Environment.NewLine}");
            }
        }
        catch
        {
            // There is nowhere left to report a logging failure.
        }
    }
}
