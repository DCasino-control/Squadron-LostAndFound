using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LostAndFound
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// Flow: LoginForm opens first. A successful login opens Form1.
        /// Log out in Form1 returns to a fresh LoginForm. Closing either window exits the app.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Sample reports so the screens are not empty. Remove this line for a clean start.
            ItemStore.SeedSampleData();

            while (true)
            {
                using (LoginForm login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        break;                       // login window closed: exit the app
                }

                using (Form1 main = new Form1())
                {
                    main.ShowDialog();

                    if (!main.LoggedOut)
                        break;                       // main window closed with X: exit the app
                }
            }
        }
    }
}
