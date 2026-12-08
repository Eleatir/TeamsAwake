using System;
using System.Threading;
using System.Windows.Forms;

namespace TeamsAwake;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Empêche deux instances simultanées.
        using var mutex = new Mutex(true, "TeamsAwake_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("TeamsAwake est déjà en cours d'exécution (icône près de l'horloge).",
                "TeamsAwake", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayApplicationContext());
    }
}
