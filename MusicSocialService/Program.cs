using System;
using System.Windows.Forms;

namespace MusicSocialService
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Сначала показываем форму входа
            using (var loginForm = new LoginForm())
            {
                if (loginForm.ShowDialog() == DialogResult.OK)
                {
                    // Если вход успешен, показываем главную форму
                    Application.Run(new MainForm());
                }
                else
                {
                    // Вход отменен или не удался
                    Application.Exit();
                }
            }
        }
    }
}