namespace InterfazGrafica
{
    internal static class Program
    {
        [System.STAThread]
        static void Main()
        {
            try
            {
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
                System.Windows.Forms.Application.Run(new login());
            }
            catch (System.Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    "Error fatal al arrancar:\n" + ex.ToString(),
                    "Error de inicio (Crash)",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Error);
            }
        }
    }
}
