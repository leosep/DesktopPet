using System;
using System.IO;
using System.Threading;
using Avalonia;

namespace DesktopPet.Avalonia;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // A named mutex is not reliably cross-process on every Unix runtime,
        // so a shared lock file keeps this simple and portable.
        using SingleInstance? instance = SingleInstance.Acquire();
        if (instance is null)
        {
            return 0;
        }

        AppDomain.CurrentDomain.UnhandledException += static (_, e) =>
            ErrorLog.Write("Unhandled exception", e.ExceptionObject as Exception);

        try
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            ErrorLog.Write("Fatal error", exception);
            return 1;
        }
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}

/// <summary>
/// Holds an exclusive file lock for the lifetime of the app. The OS releases the
/// lock automatically when the process exits, even after a crash. The file lives
/// in the app data folder because macOS periodically cleans the temp directory.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private readonly FileStream? _stream;

    private SingleInstance(FileStream? stream)
    {
        _stream = stream;
    }

    public static SingleInstance? Acquire()
    {
        try
        {
            string directory = ErrorLog.AppDataDirectory();
            Directory.CreateDirectory(directory);

            FileStream stream = new(
                Path.Combine(directory, "instance.lock"),
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 1);

            return new SingleInstance(stream);
        }
        catch (IOException exception) when (IsLockedByAnotherProcess(exception))
        {
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The lock file is unusable (read-only folder, full disk). Running
            // without the guard is better than silently refusing to start.
            ErrorLog.Write("Single-instance lock unavailable", exception);
            return new SingleInstance(null);
        }
    }

    private static bool IsLockedByAnotherProcess(IOException exception)
    {
        const int sharingViolation = unchecked((int)0x80070020);
        const int macWouldBlock = 35;
        const int linuxWouldBlock = 11;

        // .NET reports the raw errno as the HResult on Unix.
        int expected = OperatingSystem.IsWindows() ? sharingViolation
            : OperatingSystem.IsMacOS() ? macWouldBlock
            : linuxWouldBlock;
        return exception.HResult == expected;
    }

    public void Dispose()
    {
        _stream?.Dispose();
    }
}
