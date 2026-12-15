using System;
using System.Threading;
using System.Windows.Forms;

namespace CapsSwitch
{
    internal static class Program
    {
        private const string MutexName = "Local\\CapsSwitch.SingleInstance";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "Caps Switch уже запущен. Значок программы находится в трее.",
                        "Caps Switch",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                try
                {
                    Application.Run(new TrayApplicationContext());
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Не удалось запустить Caps Switch:\n\n" + ex.Message,
                        "Caps Switch",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }
    }
}
