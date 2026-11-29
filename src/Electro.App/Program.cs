// Ruta: src/Electro.App/Program.cs · Responsable: A
using System;
using System.Windows.Forms;
using Electro.Core.Comun;
using Electro.Core.Servicios;

namespace Electro.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Electro.App.Diseno.Tema.ConfigurarAplicacion();

        SistemaElectro sistema;
        try
        {
            sistema = SistemaElectro.Abrir(SistemaElectro.RutaPredeterminada());
        }
        catch (ElectroException ex)
        {
            MessageBox.Show(ex.Message, "ElectroLogística · No se pudo abrir la base de datos",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new FormPrincipal(sistema));
    }
}
