using System;
using System.IO;
using System.Threading;
using Avalonia;

namespace DesktopPet.Avalonia;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // A named mutex is not reliably cross-process on every Unix runtime,
        // so a shared lock file keeps this simple and portable.
        using SingleInstance? instance = SingleInstance.Acquire();
        if (instance is null)
        {
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}

/// <summary>
/// Holds an exclusive lock in the temp directory for the lifetime of the app.
/// The OS releases the lock automatically when the process exits.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private readonly FileStream _stream;

    private SingleInstance(FileStream stream)
    {
        _stream = stream;
    }

    public static SingleInstance? Acquire()
    {
        string path = Path.Combine(Path.GetTempPath(), "hidekel-desktop-pet.lock");

        try
        {
            FileStream stream = new(
                path,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 1,
                FileOptions.DeleteOnClose);

            return new SingleInstance(stream);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Dispose()
    {
        _stream.Dispose();
    }
}
