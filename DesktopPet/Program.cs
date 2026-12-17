using System;
using System.Threading;
using System.Windows.Forms;

namespace DesktopPet;

internal static class Program
{
    private const string MutexName = "Local\\HidekelDesktopPetCat.v1";

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--export-sprites")
        {
            SpriteFactory.ExportContactSheet(args[1]);
            return;
        }

        using Mutex? mutex = AcquireSingleInstance();
        if (mutex is null)
        {
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += static (_, e) =>
            ErrorLog.Write("Unhandled exception", e.ExceptionObject as Exception);

        // A failure in one tick or click should not close the pet or show the
        // default WinForms error dialog.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += static (_, e) =>
            ErrorLog.Write("UI exception", e.Exception);

        try
        {
            ApplicationConfiguration.Initialize();

            using var form = new PetForm();
            Application.Run(form);
        }
        catch (Exception exception)
        {
            ErrorLog.Write("Fatal error", exception);
            MessageBox.Show(
                $"Desktop Pet could not continue.\n\n{exception.Message}\n\nDetails: {ErrorLog.FilePath}",
                "Desktop Pet",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
    }

    private static Mutex? AcquireSingleInstance()
    {
        try
        {
            Mutex mutex = new(initiallyOwned: true, MutexName, out bool createdNew);
            if (createdNew)
            {
                return mutex;
            }

            mutex.Dispose();
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            // The mutex belongs to an instance running with other privileges,
            // for example one started as administrator.
            return null;
        }
    }
}
