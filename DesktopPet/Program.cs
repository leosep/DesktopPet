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

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            return;
        }

        ApplicationConfiguration.Initialize();

        using var form = new PetForm();
        Application.Run(form);
    }
}
